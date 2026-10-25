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
    /// The calendar system all displayed dates are expressed in.
    /// Changing it converts FocusDate (and therefore StartDate) into the new calendar, which is how it reaches the views:
    /// everything downstream reads the calendar off the dates it is given.
    /// The day offset of Islamic calendars can't travel on a LocalDate, so views that show date labels also bind to
    /// this directly, and use CalendarVariant.DisplayDate.
    /// </summary>
    // TODO: load from user preferences
    public CalendarVariant Calendar
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged();
            FocusDate = FocusDate.WithCalendar(value.System);
        }
    } = CalendarVariant.Gregorian;

    /// <summary>
    /// The calendar systems the user has enabled and can switch CalendarSystem between. Should contain CalendarSystem.
    /// </summary>
    // TODO: load from user preferences
    public IReadOnlyList<CalendarVariant> AvailableCalendars
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    } = [CalendarVariant.Gregorian, CalendarVariant.Hebrew];

    /// <summary>
    /// The date the user is looking at. The displayed week is the one containing this date.
    /// In the future this will be used similarly for month view, work-week view, and single-day view.
    /// Always in Calendar.System; a date in any other calendar system is converted on assignment.
    /// </summary>
    public required LocalDate FocusDate
    {
        get;
        set
        {
            value = value.WithCalendar(Calendar.System);
            if (field == value) return;
            var oldStartDate = StartDate;
            var oldVisibleDateRange = VisibleDateRange;
            field = value;
            OnPropertyChanged();
            OnStartDateChangedFrom(oldStartDate);
            OnVisibleDateRangeChangedFrom(oldVisibleDateRange);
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
            var oldVisibleDateRange = VisibleDateRange;
            field = value;
            OnPropertyChanged();
            OnStartDateChangedFrom(oldStartDate);
            OnVisibleDateRangeChangedFrom(oldVisibleDateRange);
        }
    } = IsoDayOfWeek.Sunday;

    /// <summary>
    /// The first day of the displayed week. Derived from FocusDate and FirstDayOfWeek, so it shares FocusDate's calendar.
    /// </summary>
    public LocalDate StartDate => CalendarWeek.StartOf(FocusDate, FirstDayOfWeek);

    /// <summary>
    /// The last day of the displayed week. Derived from StartDate and therefore also shares FocusDate's calendar.
    /// </summary>
    public LocalDate EndDate => CalendarWeek.EndOf(FocusDate, FirstDayOfWeek);

    public (LocalDate Start, LocalDate End) VisibleDateRange => (StartDate, EndDate);

    /// <summary>
    /// The span of time shown in the UI. Also controls how far Previous/Next move FocusDate.
    /// Only the week view exists today.
    /// </summary>
    public CalendarViewKind ViewKind { get; set; } = CalendarViewKind.Week;

    public void GoToToday() =>
        FocusDate = SystemClock.Instance.GetCurrentInstant().InZone(TimeZone).Date;

    public void GoToPrevious() => FocusDate = Step(-1);

    public void GoToNext() => FocusDate = Step(1);

    /// <summary>
    /// Returns the FocusDate that is the given number of view-units away, snapped to the start of that unit.
    /// </summary>
    private LocalDate Step(int offset) => ViewKind switch
    {
        CalendarViewKind.Week => StartDate.PlusWeeks(offset),
        _ => throw new ArgumentOutOfRangeException(nameof(offset), ViewKind, null)
    };

    public void Dispose() => Sync.Dispose();

    public override string ToString() =>
        $"ViewModel: State = {Sync.State}, Calendar = {Calendar}, FocusDate = {FocusDate}, StartDate = {StartDate}";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private void OnStartDateChangedFrom(LocalDate oldStartDate)
    {
        if (StartDate != oldStartDate) OnPropertyChanged(nameof(StartDate));
    }

    private void OnVisibleDateRangeChangedFrom((LocalDate Start, LocalDate End) oldVisibleDateRange)
    {
        if (VisibleDateRange == oldVisibleDateRange) return;
        OnPropertyChanged(nameof(VisibleDateRange));

        // Events are only fetched for the visible range, so a new range needs a new fetch.
        // Fire-and-forget is safe: ReloadEventsAsync handles its own errors and reports them through Sync.State.
        _ = Sync.ReloadEventsAsync(StartDate, TimeZone);
    }
}
