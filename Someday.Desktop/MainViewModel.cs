using NodaTime;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Someday.Core;
using Someday.Core.View;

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

    /// <summary>
    /// The date the user is looking at. The displayed week is the one containing this date.
    /// In the future this will be used similarly for month view, work-week view, and single-day view.
    /// </summary>
    public required LocalDate FocusDate
    {
        get;
        set
        {
            if (field == value) return;
            var oldStartDate = StartDate;
            field = value;
            OnPropertyChanged();
            OnStartDateChangedFrom(oldStartDate);
        }
    }

    // TODO: load from user preferences
    public IsoDayOfWeek FirstDayOfWeek
    {
        get;
        set
        {
            if (field == value) return;
            var oldStartDate = StartDate;
            field = value;
            OnPropertyChanged();
            OnStartDateChangedFrom(oldStartDate);
        }
    } = IsoDayOfWeek.Sunday;

    /// <summary>
    /// The first day of the displayed week. Derived from FocusDate and FirstDayOfWeek.
    /// </summary>
    public LocalDate StartDate => CalendarWeek.StartOf(FocusDate, FirstDayOfWeek);

    public void Dispose() => Sync.Dispose();

    public override string ToString() =>
        $"ViewModel: State = {Sync.State}, FocusDate = {FocusDate}, StartDate = {StartDate}";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private void OnStartDateChangedFrom(LocalDate oldStartDate)
    {
        if (StartDate != oldStartDate) OnPropertyChanged(nameof(StartDate));
    }
}
