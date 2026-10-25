using NodaTime;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Responses;
using Someday.Core;
using Someday.Sync;

namespace Someday.Desktop;

/// <summary>
/// Handles external calendar sign-in and event fetching.
/// Raises EventsLoaded when new events arrive.
/// </summary>
/// <remarks>
/// Threading contract same as MainViewModel - UI thread only. See there for more.
/// </remarks>
public sealed class SyncViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly string clientSecretsPath;
    private readonly CancellationTokenSource shutdown = new();

    private GoogleCalendarAuth? auth;
    private UserCredential? credential;

    private CancellationTokenSource? currentFetch;

    public SyncViewModel(string clientSecretsPath)
    {
        this.clientSecretsPath = clientSecretsPath;
    }

    public event Action<EventCollection>? EventsLoaded;

    public CalendarSyncState State
    {
        get;
        private set
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged();
        }
    } = CalendarSyncState.SignedOut;

    public string StatusMessage
    {
        get;
        private set
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged();
        }
    } = string.Empty;

    /// <summary>
    /// Startup path. Tries the token cache and, on a hit, goes straight to loading events.
    /// If signed out, does not try to sign in; that should be triggered by user action.
    /// </summary>
    public async Task StartAsync(LocalDate startDate, DateTimeZone timeZone)
    {
        if (!File.Exists(clientSecretsPath))
        {
            Fail($"No OAuth client file at '{clientSecretsPath}'.");
            return;
        }

        try
        {
            auth = await GoogleCalendarAuth.CreateAsync(clientSecretsPath, cancellationToken: shutdown.Token);
            credential = await auth.TryRestoreAsync(shutdown.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            Fail($"Could not read '{clientSecretsPath}': {exception.Message}", exception);
            return;
        }

        if (credential is null)
        {
            State = CalendarSyncState.SignedOut;
            StatusMessage = "Connect your Google account to see your calendar.";
            return;
        }

        await LoadEventsAsync(startDate, timeZone);
    }

    /// <summary>
    /// Interactive sign-in path. Opens a browser window to let the user authenticate.
    /// Must be cancelable and triggered by user action.
    /// </summary>
    public async Task SignInAsync(LocalDate startDate, DateTimeZone timeZone)
    {
        if (auth is null || State is CalendarSyncState.Authorizing or CalendarSyncState.Loading) return;

        State = CalendarSyncState.Authorizing;
        StatusMessage = "Finish signing in in your browser...";

        try
        {
            credential = await auth.AuthorizeAsync(shutdown.Token);
        }
        catch (OperationCanceledException)
        {
            State = CalendarSyncState.SignedOut;
            StatusMessage = "Sign-in cancelled.";
            return;
        }
        catch (Exception exception)
        {
            Fail($"Sign-in failed: {exception.Message}", exception);
            return;
        }

        await LoadEventsAsync(startDate, timeZone);
    }

    /// <summary>
    /// Refetches events for a new date range without showing a loading screen.
    /// Used when moving forwards and backwards in time.
    /// </summary>
    public async Task ReloadEventsAsync(LocalDate startDate, DateTimeZone timeZone)
    {
        // Before the first load completes there is nothing to reload; startup or sign-in will do the loading.
        if (State is not CalendarSyncState.Ready) return;

        await LoadEventsAsync(startDate, timeZone, showLoading: false);
    }

    private async Task LoadEventsAsync(LocalDate startDate, DateTimeZone timeZone, bool showLoading = true)
    {
        if (credential is null) return;

        if (showLoading)
        {
            State = CalendarSyncState.Loading;
            StatusMessage = "Loading events...";
        }

        // Cancel previous request, if any exists.
        // ReSharper disable once MethodHasAsyncOverload
        currentFetch?.Cancel();
        using var fetch = CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token);
        currentFetch = fetch;

        EventCollection events;
        try
        {
            using var client = new GoogleCalendarClient(credential);
            var from = startDate.AtStartOfDayInZone(timeZone);
            var to = startDate.PlusDays(7).AtStartOfDayInZone(timeZone);

            events = new EventCollection(await client.FetchCalendarEvents(from, to, cancellationToken: fetch.Token)
                .ToListAsync());
            // The fetch may have finished just as a newer one cancelled it
            // Its result is stale either way, so we throw on any cancellation regardless
            fetch.Token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            // Window is closing, or a newer fetch took over
            return;
        }
        catch (TokenResponseException exception)
        {
            credential = null;
            State = CalendarSyncState.SignedOut;
            StatusMessage = $"Google rejected the saved sign-in ({exception.Error?.Error ?? "unknown"}). Please connect again.";
            return;
        }
        catch (Exception exception)
        {
            Fail($"Could not load events: {exception.Message}", exception);
            return;
        }
        finally
        {
            // Clear the field so a later fetch doesn't try to cancel this one after `using` has disposed it.
            if (currentFetch == fetch) currentFetch = null;
        }

        EventsLoaded?.Invoke(events);
        State = CalendarSyncState.Ready;
        StatusMessage = string.Empty;
    }

    private void Fail(string message, Exception? exception = null)
    {
        Console.Error.WriteLine(exception is null ? message : $"{message}{Environment.NewLine}{exception}");
        State = CalendarSyncState.Failed;
        StatusMessage = message;
    }

    public void Dispose()
    {
        shutdown.Cancel();
        shutdown.Dispose();
        auth?.Dispose();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
