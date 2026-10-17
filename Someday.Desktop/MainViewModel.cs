using NodaTime;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Someday.Core;

namespace Someday.Desktop;

/// <summary>
/// Top-level application state, including the calendar sync state and the current view.
/// </summary>
/// <remarks>
/// Every public member must be accessed from the UI thread only.
/// The async methods here are safe to await from a UI event handler. Eto's GTK platform installs a
/// SynchronizationContext when the Application object is constructed, so each `await` resumes on the UI thread, causing
/// any PropertyChanged events to fire there as well.
/// Any logic that starts outside the UI thread must call in using Eto.Forms.Application.Instance.Invoke instead.
///
/// (This is not to be confused with GTK#'s native behavior which _does_ leave SynchronizationContext as null.
/// Eto.Forms supplies an abstraction on top of GTK# to achieve this safety.)
/// </remarks>
public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    public MainViewModel(string clientSecretsPath)
    {
        Sync = new SyncViewModel(clientSecretsPath);
        Sync.EventsLoaded += events => Events = events;
    }

    public SyncViewModel Sync { get; }

    public EventCollection Events
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    } = new EventCollection([]);

    public required DateTimeZone TimeZone
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    public LocalDate StartDate
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged();
        }
    }

    public void Dispose() => Sync.Dispose();

    public override string ToString() => $"ViewModel: State = {Sync.State}, StartDate = {StartDate}";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
