using System.Collections.ObjectModel;
using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core;
using Someday.Core.View;
using static Someday.Core.View.CalendarViewContent;

namespace Someday.Desktop;

/// <summary>
/// A view that displays a span of days.
/// Primarily used for week views, but can be adapted for any range of days.
/// </summary>
public sealed class DaySpanView : Panel
{
    // All calendar systems supported by NodaTime have 7-day weeks, so this is an assumption we can make.
    // We will not make an assumption on what the first day of the week is since that is culture-specific.
    private const int DaysInWeek = 7;

    private readonly Collection<DayTitleView> _dayTitles =
        [.. Enumerable.Range(0, DaysInWeek).Select(i => new DayTitleView { IsFirstDayOfSpan = i == 0 })];

    private readonly Collection<DayColumnView> _dayColumns =
        [.. Enumerable.Range(0, DaysInWeek).Select(_ => new DayColumnView())];

    private readonly Scrollable _eventsScrollable;

    /// <summary>
    /// Ticks once a minute, on the minute, to keep the today highlight and current time line up to date.
    /// </summary>
    private readonly UITimer _clockTimer = new();

    /// <summary>
    /// Flag indicating whether the current time has been scrolled into view.
    /// We only want to do that once, so this is here to keep track.
    /// </summary>
    private bool _hasScrolledToNow;

    public EventCollection? Events
    {
        get;
        set
        {
            field = value;
            UpdateDayColumnsWithEvents();
        }
    }

    public DateTimeZone? TimeZone
    {
        get;
        set
        {
            field = value;
            UpdateDayColumnsWithEvents();
            UpdateCurrentTime();
            ScrollToCurrentTime();
        }
    }

    public LocalDate StartDate
    {
        get;
        set
        {
            field = value;
            for (var i = 0; i < DaysInWeek; i++)
            {
                var date = field.PlusDays(i);
                _dayTitles[i].Date = date;
                _dayColumns[i].Date = date;
            }
            UpdateDayColumnsWithEvents();
            UpdateCurrentTime();
        }
    }

    /// <summary>
    /// The calendar the day titles are labeled in. StartDate must already be in its calendar system.
    /// </summary>
    public CalendarVariant? Calendar
    {
        get;
        set
        {
            field = value;
            foreach (var dayTitle in _dayTitles) dayTitle.Calendar = value;
        }
    }

    /// <summary>
    /// Scrolls so the current time is vertically centered in the viewport, clamped to the scrollable range.
    /// Runs once, the first time both the time zone and a viewport size are available.
    /// </summary>
    private void ScrollToCurrentTime()
    {
        if (_hasScrolledToNow || TimeZone is not { } timeZone) return;

        var viewportHeight = _eventsScrollable.ClientSize.Height;
        if (viewportHeight <= 0) return;
        _hasScrolledToNow = true;

        var now = SystemClock.Instance.GetCurrentInstant().InZone(timeZone).TimeOfDay;
        var maxScroll = Math.Max(0, DaySpanViewHelpers.DayColumnHeight - viewportHeight);
        var target = Math.Clamp(DaySpanViewHelpers.TimeSpanYPosition(now) - viewportHeight / 2, 0, maxScroll);

        // Defer so the scroll isn't overwritten by the platform's own layout pass.
        Application.Instance.AsyncInvoke(() => _eventsScrollable.ScrollPosition = new Point(0, target));
    }

    /// <summary>
    /// Highlights the day title for today's date and shows the current time line in today's column,
    /// if today is in the span.
    /// </summary>
    private void UpdateCurrentTime()
    {
        if (TimeZone is not { } timeZone) return;

        var now = SystemClock.Instance.GetCurrentInstant().InZone(timeZone).LocalDateTime;
        foreach (var dayTitle in _dayTitles)
        {
            dayTitle.IsToday = dayTitle.Date == now.Date.WithCalendar(dayTitle.Date.Calendar);
        }
        foreach (var dayColumn in _dayColumns)
        {
            dayColumn.CurrentTime = dayColumn.Date == now.Date.WithCalendar(dayColumn.Date.Calendar)
                ? now.TimeOfDay
                : null;
        }
    }

    /// <summary>
    /// Sets the clock timer to fire just after the next minute starts, which is the smallest change in time the
    /// current time line can show.
    /// </summary>
    private void ScheduleClockTick()
    {
        var millisecondsIntoMinute = SystemClock.Instance.GetCurrentInstant().ToUnixTimeMilliseconds() % 60_000;
        // A little past the minute, so an early tick doesn't land at the end of the previous minute
        _clockTimer.Interval = (60_000 - millisecondsIntoMinute + 50) / 1000.0;
        _clockTimer.Start();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // The time may have moved on while this view was not shown
        UpdateCurrentTime();
        ScheduleClockTick();
    }

    protected override void OnUnLoad(EventArgs e)
    {
        base.OnUnLoad(e);
        _clockTimer.Stop();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _clockTimer.Dispose();
        base.Dispose(disposing);
    }

    private LocalDate EndDate => StartDate.PlusDays(DaysInWeek - 1);

    private void UpdateDayColumnsWithEvents()
    {
        // If this method is called before all essential properties are set, return immediately without doing anything
        if (Events is not { } events || TimeZone is not { } timeZone) return;

        foreach (var dayColumn in _dayColumns)
        {
            dayColumn.Items = [];
        }
        var filteredEvents = TimedDaySpanItems(events, StartDate, EndDate, timeZone);
        var timedItemsGroupedByDate = filteredEvents
            .OfType<TimedDaySpanItem>()
            .GroupBy(item => item.SpanDate);
        foreach (var group in timedItemsGroupedByDate)
        {
            var date = group.Key;
            var dayColumn = _dayColumns.FirstOrDefault(dc => dc.Date == date);
            dayColumn?.Items = group.ToList();
        }
    }

    public DaySpanView()
    {
        // Empty spacer with the same fixed width as the time column, so day titles line up with day columns
        var headerSpacer = new Panel { Width = DaySpanViewHelpers.TimeColumnWidth };
        var headerRow = TableLayout.Horizontal(
            _dayTitles.Count + 1,
            [
                new TableCell(headerSpacer),
                // Use scaleWidth so the width given in DayTitle acts only as a base width to be scaled proportionally.
                .. _dayTitles.Select(dayTitle => new TableCell(dayTitle, scaleWidth: true))
            ]
        );
        headerRow.Spacing = new Size(0, 0);

        // Everything in the events row should be scrollable at once (time column and all days),
        // which is more easily achievable with 2 TableLayouts of 1 row each as opposed to one 2x2 table
        var eventsRow = TableLayout.Horizontal(
            _dayColumns.Count + 1,
            [
                new TableCell(new TimeColumnView()),  // no scaleWidth so it doesn't grow with the other columns
                .. _dayColumns.Select(dayColumn => new TableCell(dayColumn, scaleWidth: true))
            ]
        );
        eventsRow.Spacing = new Size(0, 0);

        _eventsScrollable = new Scrollable
        {
            Content = eventsRow,
            Border = BorderType.None,
            ExpandContentWidth = true,
            ExpandContentHeight = false
        };
        // The viewport height is only known once layout has run, so wait for the first real size.
        _eventsScrollable.SizeChanged += (_, _) => ScrollToCurrentTime();

        _clockTimer.Elapsed += (_, _) =>
        {
            // Each tick's interval is different (time left until the next minute), so restart rather than repeat
            _clockTimer.Stop();
            UpdateCurrentTime();
            ScheduleClockTick();
        };

        var mainLayout = new TableLayout
        {
            Rows =
            {
                headerRow,
                _eventsScrollable
            }
        };

        Content = mainLayout;
    }
}
