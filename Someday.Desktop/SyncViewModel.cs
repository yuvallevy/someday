using System.ComponentModel;
using System.Runtime.CompilerServices;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Responses;
using Someday.Core;
using Someday.Core.EventTypes;
using Someday.Storage;
using Someday.Sync;

namespace Someday.Desktop;

/// <summary>
/// Handles external calendar sign-in and event fetching, and keeps the fetched events on disk.
/// Raises EventsLoaded when events arrive, from disk or from Google.
/// </summary>
/// <remarks>
/// Threading contract same as MainViewModel - UI thread only. See there for more.
/// </remarks>
public sealed class SyncViewModel : INotifyPropertyChanged, IDisposable
{
    // How the Google calendar is identified in the store. Only one account and its primary calendar exist for now.
    private const string GoogleProvider = "google";
    private const string PrimaryCalendar = "primary";

    private readonly string clientSecretsPath;
    private readonly CancellationTokenSource shutdown = new();

    private GoogleCalendarAuth? auth;
    private UserCredential? credential;

    private EventStore? store;  // Null if the database can't be opened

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
    /// Startup path. Tries the token cache and, on a hit, shows the events saved on disk, then fetches fresh ones.
    /// If signed out, does not try to sign in; that should be triggered by user action.
    /// </summary>
    public async Task StartAsync()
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

        var saved = await OpenStoreAsync();
        if (saved.Count > 0)
        {
            EventsLoaded?.Invoke(new EventCollection(saved));
            State = CalendarSyncState.Ready;
            StatusMessage = string.Empty;
        }

        // With saved events on screen, refresh them in the background instead of showing the loading screen.
        await LoadEventsAsync(showLoading: saved.Count == 0);
    }

    /// <summary>
    /// Interactive sign-in path. Opens a browser window to let the user authenticate.
    /// Must be cancelable and triggered by user action.
    /// </summary>
    public async Task SignInAsync()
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

        await OpenStoreAsync();
        await LoadEventsAsync(showLoading: true);
    }

    /// <summary>
    /// Opens the event database, if not open yet, and returns the events saved in it.
    /// </summary>
    private async Task<IReadOnlyList<IEvent>> OpenStoreAsync()
    {
        try
        {
            // Off the UI thread: opening may create or migrate the database, and loading reads every event.
            var (opened, saved) = await Task.Run(() =>
            {
                var eventStore = store ?? new EventStore(EventStore.DefaultPath);
                return (eventStore, eventStore.LoadAll());
            });
            store = opened;
            return saved;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Could not open the event database at '{EventStore.DefaultPath}':{Environment.NewLine}{exception}");
            return [];
        }
    }

    /// <summary>
    /// Fetches the whole calendar, saves it, and replaces any events loaded before.
    /// </summary>
    private async Task LoadEventsAsync(bool showLoading)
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

        IReadOnlyList<IEvent> events;
        try
        {
            using var client = new GoogleCalendarClient(credential);
            var fetched = await client.FetchCalendarEvents(cancellationToken: fetch.Token).ToListAsync(fetch.Token);
            events = await Task.Run(() => Save(fetched), fetch.Token);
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
        catch (Exception exception) when (State is CalendarSyncState.Ready)
        {
            // Saved events are already on screen; keep showing them rather than replacing them with an error.
            Console.Error.WriteLine($"Could not refresh events:{Environment.NewLine}{exception}");
            StatusMessage = $"Could not refresh events: {exception.Message}";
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

        EventsLoaded?.Invoke(new EventCollection(events));
        State = CalendarSyncState.Ready;
        StatusMessage = string.Empty;
    }

    /// <summary>
    /// Replaces the saved Google events with the fetched ones and returns them as stored, with their stable ids.
    /// Without a database, returns the fetched events as they are.
    /// </summary>
    private IReadOnlyList<IEvent> Save(IReadOnlyList<RemoteEvent> fetched)
    {
        if (store is null) return fetched.Select(remote => remote.Event).ToList();

        var calendarId = store.GetOrCreateCalendar(GoogleProvider, account: null, remoteId: PrimaryCalendar);
        store.WriteEvents(calendarId, fetched);
        return store.LoadAll();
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
