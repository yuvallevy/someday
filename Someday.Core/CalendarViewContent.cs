using NodaTime;
using Someday.Core.EventTypes;

namespace Someday.Core;

public static class CalendarViewContent
{
    // All calendar systems supported by NodaTime have 7-day weeks, so this is an assumption we can make.
    // We will not make an assumption on what the first day of the week is since that is culture-specific.
    private const int DaysInWeek = 7;

    /// <summary>
    /// Returns a list of events that are visible in the week starting on the given date, in the given time zone.
    /// </summary>
    /// <remarks>
    /// The returned list is sorted by start instant, accounting for both time zone and calendar system:
    /// September 14, 2026 AD, 8:00 am Eastern Daylight Time     = 2026-09-14T12:00:00Z - comes first;
    /// 3 Tishri, 5787 AM, 10:00 am Atlantic Daylight Time       = 2026-09-14T13:00:00Z - comes second;
    /// 1 Rabi' al-Thani, 1448 AH, 7:00 am Pacific Daylight Time = 2026-09-14T14:00:00Z - comes third.
    /// </remarks>
    public static IReadOnlyList<TimedEvent> TimedEventsForWeek(EventCollection events, LocalDate startDate, DateTimeZone zone)
    {
        var endDate = startDate.PlusDays(DaysInWeek - 1);
        return events
            .OfType<TimedEvent>()
            .Where(evt => ShowEventInSpan(evt, startDate, endDate, zone))
            .OrderBy(evt => evt.StartInstant)
            .ToList();
    }

    public static IReadOnlyList<AllDayEvent> AllDayEventsForWeek(EventCollection events, LocalDate startDate, DateTimeZone zone)
    {
        var endDate = startDate.PlusDays(DaysInWeek - 1);
        return events
            .OfType<AllDayEvent>()
            .Where(evt => ShowEventInSpan(evt, startDate, endDate, zone))
            .OrderBy(evt => evt.StartInstant)
            .ToList();
    }

    /// <summary>
    /// Returns true if the given event is visible in the given time span.
    /// `startDate` and `endDate` are both inclusive and must be in the same calendar system.
    /// </summary>
    private static bool ShowEventInSpan(IEvent evt, LocalDate startDate, LocalDate endDate, DateTimeZone zone)
    {
        if (startDate.Calendar != endDate.Calendar)
            throw new ArgumentException("Start and end dates must be in the same calendar system.");

        var displayCalendar = startDate.Calendar;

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
        return eventStartDateAsDisplayed >= startDate && eventStartDateAsDisplayed <= endDate
            || eventEndDateAsDisplayed >= startDate && eventEndDateAsDisplayed <= endDate;
    }
}