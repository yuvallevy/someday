using NodaTime;
using Someday.Core.EventTypes;

namespace Someday.Core.View;

public static class CalendarViewContent
{
    /// <summary>
    /// Returns a list of day span items that are visible between the given start and end dates, in the given time zone.
    /// </summary>
    /// <remarks>
    /// The returned list is sorted by start instant, accounting for both time zone and calendar system:
    /// September 14, 2026 AD, 8:00 am Eastern Daylight Time     = 2026-09-14T12:00:00Z - comes first;
    /// 3 Tishri, 5787 AM, 10:00 am Atlantic Daylight Time       = 2026-09-14T13:00:00Z - comes second;
    /// 1 Rabi' al-Thani, 1448 AH, 7:00 am Pacific Daylight Time = 2026-09-14T14:00:00Z - comes third.
    /// </remarks>
    public static IReadOnlyList<IDaySpanItem> TimedDaySpanItems(EventCollection events,
        LocalDate startDateInclusive,
        LocalDate endDateInclusive,
        DateTimeZone zone)
    {
        return events
            .OccurrencesBetween(startDateInclusive, endDateInclusive)
            .OfType<TimedEvent>()
            .Where(evt => ShowEventInSpan(evt, startDateInclusive, endDateInclusive, zone))
            .OrderBy(evt => evt.StartInstant)
            .SelectMany(evt => ToDaySpanItems(evt, zone, startDateInclusive.Calendar))
            // Events can begin before the day span or end after it,
            // so we should filter out any items that do not fall within the current week.
            .Where(item =>
                // Anything that's not a TimedDaySpanItem is already within the current span, so we can just count it.
                item is not TimedDaySpanItem timedDaySpanItem ||
                // TimedDaySpanItems can fall outside the current span if they cross midnight, so they require extra logic.
                timedDaySpanItem.SpanDate >= startDateInclusive && timedDaySpanItem.SpanDate <= endDateInclusive)
            .ToList();
    }

    public static IReadOnlyList<AllDayDaySpanItem> AllDayDaySpanItems(EventCollection events,
        LocalDate startDateInclusive,
        LocalDate endDateInclusive,
        DateTimeZone zone)
    {
        return events
            .OccurrencesBetween(startDateInclusive, endDateInclusive)
            .OfType<AllDayEvent>()
            .Where(evt => ShowEventInSpan(evt, startDateInclusive, endDateInclusive, zone))
            .OrderBy(evt => evt.StartInstant)
            .Select(evt => ToDaySpanItem(evt, startDateInclusive.Calendar))
            .ToList();
    }

    private static IEnumerable<IDaySpanItem> ToDaySpanItems(TimedEvent timedEvent, DateTimeZone zone, CalendarSystem calendar)
    {
        var startTimeLocal = timedEvent.StartTime.WithZone(zone).WithCalendar(calendar).LocalDateTime;
        var endTimeLocal = timedEvent.EndTime.WithZone(zone).WithCalendar(calendar).LocalDateTime;
        var startDateInView = timedEvent.StartTime.WithZone(zone).WithCalendar(calendar).Date;
        var endDateInView = timedEvent.EndTime.WithZone(zone).WithCalendar(calendar).Date;
        var startTimeInView = timedEvent.StartTime.WithZone(zone).WithCalendar(calendar).TimeOfDay;
        var endTimeInView = timedEvent.EndTime.WithZone(zone).WithCalendar(calendar).TimeOfDay;
        if (startDateInView == endDateInView)
        {
            // Simple case - event spans a range of times within a single day; only one day span item is needed.
            yield return new TimedDaySpanItem(
                timedEvent.Name,
                timedEvent.Description,
                startTimeLocal,
                endTimeLocal,
                startDateInView,
                startTimeInView,
                endTimeInView);
        }
        else if (startDateInView.PlusDays(1) == endDateInView)
        {
            // Event spans a range of times that crosses midnight in the current view.
            // Two day span items are needed: one for the first day, and one for the second day.
            yield return new TimedDaySpanItem(
                timedEvent.Name,
                timedEvent.Description,
                startTimeLocal,
                endTimeLocal,
                startDateInView,
                startTimeInView,
                LocalTime.MaxValue
            );
            yield return new TimedDaySpanItem(
                timedEvent.Name,
                timedEvent.Description,
                startTimeLocal,
                endTimeLocal,
                endDateInView,
                LocalTime.MinValue,
                endTimeInView
            );
        }
        else
        {
            // Event spans more than two days. We'll show this event at the top, where all-day events are, so it doesn't
            // take up so much space (similar to how Google Calendar handles all multi-day events).
            yield return new AllDayDaySpanItem(timedEvent.Name, timedEvent.Description, startDateInView, endDateInView);
        }
    }

    private static AllDayDaySpanItem ToDaySpanItem(AllDayEvent allDayEvent, CalendarSystem calendar)
    {
        var startDateInView = allDayEvent.StartDate.WithCalendar(calendar);
        var endDateInView = allDayEvent.EndDate.WithCalendar(calendar);
        return new AllDayDaySpanItem(allDayEvent.Name, allDayEvent.Description, startDateInView, endDateInView);
    }

    /// <summary>
    /// Returns true if the given event is visible in the given time span.
    /// `startDateInclusive` and `endDateInclusive` must be in the same calendar system.
    /// </summary>
    private static bool ShowEventInSpan(IEvent evt, LocalDate startDateInclusive, LocalDate endDateInclusive, DateTimeZone zone)
    {
        if (startDateInclusive.Calendar != endDateInclusive.Calendar)
            throw new ArgumentException("Start and end dates must be in the same calendar system.");

        var displayCalendar = startDateInclusive.Calendar;

        LocalDate eventStartDateAsDisplayed;
        LocalDate eventEndDateAsDisplayed;
        if (evt is TimedEvent timedEvent)
        {
            eventStartDateAsDisplayed = timedEvent.StartTime.WithZone(zone).WithCalendar(displayCalendar).Date;
            eventEndDateAsDisplayed = timedEvent.EndTime.WithZone(zone).WithCalendar(displayCalendar).Date;
        }
        else if (evt is AllDayEvent allDayEvent)
        {
            eventStartDateAsDisplayed = allDayEvent.StartDate.WithCalendar(displayCalendar);
            eventEndDateAsDisplayed = allDayEvent.EndDate.WithCalendar(displayCalendar);
        }
        else
        {
            throw new ArgumentException("Unknown event type.");
        }

        // If the event starts OR ends within the span, show it.
        return eventStartDateAsDisplayed >= startDateInclusive && eventStartDateAsDisplayed <= endDateInclusive
            || eventEndDateAsDisplayed >= startDateInclusive && eventEndDateAsDisplayed <= endDateInclusive;
    }
}
