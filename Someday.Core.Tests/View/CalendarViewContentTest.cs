using System.Collections.Generic;
using System.Linq;
using NodaTime;
using Someday.Core.EventTypes;
using Someday.Core.Recurrence;
using Someday.Core.View;

namespace Someday.Core.Tests.View;

public class CalendarViewContentTest
{
    private static readonly DateTimeZone EasternTime = DateTimeZoneProviders.Tzdb["America/New_York"];
    private static readonly DateTimeZone PacificTime = DateTimeZoneProviders.Tzdb["America/Los_Angeles"];

    private readonly HashSet<IEvent> _eventsInGregorianCalendar =
    [
        new TimedEvent(
            "Event 1",
            "Description 1",
            new LocalDateTime(2026, 9, 14, 10, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime),
            new LocalDateTime(2026, 9, 14, 11, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime)
        ),
        new TimedEvent(
            "Event 2",
            "Description 2",
            new LocalDateTime(2026, 9, 16, 14, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime),
            new LocalDateTime(2026, 9, 16, 15, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime)
        ),
        new TimedEvent(
            "Event 3",
            "Description 3",
            // 2026-09-19 22:00 PT = 2026-09-20 01:00 ET, so outside the span when viewed in ET
            new LocalDateTime(2026, 9, 19, 22, 0, CalendarSystem.Gregorian).InZoneLeniently(PacificTime),
            new LocalDateTime(2026, 9, 19, 23, 0, CalendarSystem.Gregorian).InZoneLeniently(PacificTime)
        ),
        new TimedEvent(
            "Event 4",
            "Description 4",
            new LocalDateTime(2026, 9, 22, 14, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime),
            new LocalDateTime(2026, 9, 22, 15, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime)
        ),
        new AllDayEvent(
            "Event A",
            "Description A",
            new LocalDate(2026, 9, 14, CalendarSystem.Gregorian),
            new LocalDate(2026, 9, 14, CalendarSystem.Gregorian)
        ),
        new AllDayEvent(
            "Event B",
            "Description B",
            new LocalDate(2026, 9, 16, CalendarSystem.Gregorian),
            new LocalDate(2026, 9, 17, CalendarSystem.Gregorian)
        )
    ];

    private readonly HashSet<IEvent> _eventsInHebrewCalendar =
    [
        new TimedEvent(
            "Event 5",
            "Description 5",
            // AM 5787-01-04 = CE 2026-09-15
            new LocalDateTime(5787, 1, 4, 9, 0, CalendarSystem.HebrewCivil).InZoneLeniently(EasternTime),
            new LocalDateTime(5787, 1, 4, 10, 0, CalendarSystem.HebrewCivil).InZoneLeniently(EasternTime)
        ),
        new TimedEvent(
            "Event 6",
            "Description 6",
            // AM 5787-01-06 = CE 2026-09-17
            new LocalDateTime(5787, 1, 6, 13, 0, CalendarSystem.HebrewCivil).InZoneLeniently(EasternTime),
            new LocalDateTime(5787, 1, 6, 14, 0, CalendarSystem.HebrewCivil).InZoneLeniently(EasternTime)
        ),
        new AllDayEvent(
            "Event C",
            "Description C",
            new LocalDate(5787, 1, 4, CalendarSystem.HebrewCivil),
            new LocalDate(5787, 1, 4, CalendarSystem.HebrewCivil)
        )
    ];

    private readonly HashSet<IEvent> _mixedRecurringAndOneOffEvents =
    [
        new TimedEvent(
            "One-Off Event 1",  // Outside the span
            "Description of one-off event",
            new LocalDateTime(2026, 8, 31, 10, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime),
            new LocalDateTime(2026, 8, 31, 11, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime)
        ),
        new TimedEvent(
            "One-Off Event 2",  // Inside the span
            "Description of one-off event",
            new LocalDateTime(2026, 9, 14, 10, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime),
            new LocalDateTime(2026, 9, 14, 11, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime)
        ),
        new TimedEvent(
            "Recurring Event",  // Starts outside the span but recurs weekly
            "Description of recurring event",
            new LocalDateTime(2026, 8, 31, 9, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime),
            new LocalDateTime(2026, 8, 31, 10, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime)
        )
        {
            Recurrence = new Recurrence<TimedEvent>(new RecurrenceSet(new RecurrenceRule { Frequency = Frequency.Weekly, Count = 14 }))
        }
    ];

    private readonly HashSet<IEvent> _mixedCalendarRecurringEvents =
    [
        // Alex celebrates their birthday every year on September 17th.
        // Ofir celebrates their birthday every year on 4 Tishri.
        // Their birthdays did not fall within the same week on the year they were born,
        // but they do fall within the same week in 2026.
        new AllDayEvent(
            "Alex's birthday",
            "",
            new LocalDate(2001, 9, 17, CalendarSystem.Gregorian),
            new LocalDate(2001, 9, 17, CalendarSystem.Gregorian)
        )
        {
            Recurrence = new Recurrence<AllDayEvent>(new RecurrenceSet(new RecurrenceRule { Frequency = Frequency.Yearly, Scale = CalendarSystem.Gregorian }))
        },
        new AllDayEvent(
            "Ofir's birthday",
            "",
            new LocalDate(5761, 1, 4, CalendarSystem.HebrewCivil),  // Not in the current span in 2001, but within it in 2026
            new LocalDate(5761, 1, 4, CalendarSystem.HebrewCivil)
        )
        {
            Recurrence = new Recurrence<AllDayEvent>(new RecurrenceSet(new RecurrenceRule { Frequency = Frequency.Yearly, Scale = CalendarSystem.HebrewCivil }))
        }
    ];

    private readonly LocalDate _startDateGregorian = new(2026, 9, 13, CalendarSystem.Gregorian);
    private readonly LocalDate _endDateGregorian = new(2026, 9, 19, CalendarSystem.Gregorian);
    private readonly LocalDate _startDateHebrew = new(5787, 1, 2, CalendarSystem.HebrewCivil);
    private readonly LocalDate _endDateHebrew = new(5787, 1, 8, CalendarSystem.HebrewCivil);

    [Fact]
    public void TimedEventsForDaySpan_GregorianOnly_GregorianEasternView()
    {
        Assert.Equal(
            // Event 3 is outside the span in Eastern Time, Event 4 is outside the span in all timezones
            ["Event 1", "Event 2"],
            CalendarViewContent.TimedDaySpanItems(new EventCollection(_eventsInGregorianCalendar),
                _startDateGregorian, _endDateGregorian, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedEventsForDaySpan_GregorianOnly_GregorianPacificView()
    {
        Assert.Equal(
            ["Event 1", "Event 2", "Event 3"],
            CalendarViewContent.TimedDaySpanItems(new EventCollection(_eventsInGregorianCalendar),
                    _startDateGregorian, _endDateGregorian, PacificTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedEventsForDaySpan_GregorianAndHebrew_GregorianEasternView()
    {
        Assert.Equal(
            ["Event 1", "Event 5", "Event 2", "Event 6"],
            CalendarViewContent.TimedDaySpanItems(new EventCollection(_eventsInGregorianCalendar.Union(_eventsInHebrewCalendar)),
                    _startDateGregorian, _endDateGregorian, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedEventsForDaySpan_GregorianOnly_HebrewEasternView()
    {
        Assert.Equal(
            ["Event 1", "Event 2"],  // Event 3 is outside the span
            CalendarViewContent.TimedDaySpanItems(new EventCollection(_eventsInGregorianCalendar),
                    _startDateHebrew, _endDateHebrew, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedEventsForDaySpan_GregorianAndHebrew_HebrewEasternView()
    {
        Assert.Equal(
            ["Event 1", "Event 5", "Event 2", "Event 6"],
            CalendarViewContent.TimedDaySpanItems(new EventCollection(_eventsInGregorianCalendar.Union(_eventsInHebrewCalendar)),
                    _startDateHebrew, _endDateHebrew, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayEventsForDaySpan_GregorianOnly_GregorianEasternView()
    {
        Assert.Equal(
            ["Event A", "Event B"],
            CalendarViewContent.AllDayDaySpanItems(new EventCollection(_eventsInGregorianCalendar),
                    _startDateGregorian, _endDateGregorian, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayEventsForDaySpan_GregorianAndHebrew_GregorianEasternView()
    {
        Assert.Equal(
            ["Event A", "Event C", "Event B"],
            CalendarViewContent.AllDayDaySpanItems(
                    new EventCollection(_eventsInGregorianCalendar.Union(_eventsInHebrewCalendar)),
                    _startDateGregorian, _endDateGregorian, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayEventsForDaySpan_GregorianOnly_HebrewEasternView()
    {
        Assert.Equal(
            ["Event A", "Event B"],
            CalendarViewContent.AllDayDaySpanItems(new EventCollection(_eventsInGregorianCalendar),
                    _startDateHebrew, _endDateHebrew, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayEventsForDaySpan_GregorianAndHebrew_HebrewEasternView()
    {
        Assert.Equal(
            ["Event A", "Event C", "Event B"],
            CalendarViewContent.AllDayDaySpanItems(
                    new EventCollection(_eventsInGregorianCalendar.Union(_eventsInHebrewCalendar)),
                    _startDateHebrew, _endDateHebrew, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedDaySpanItems_MixedRecurringAndOneOffEvents()
    {
        Assert.Equal(
            ["Recurring Event", "One-Off Event 2"],
            CalendarViewContent.TimedDaySpanItems(new EventCollection(_mixedRecurringAndOneOffEvents),
                    _startDateGregorian, _endDateGregorian, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayDaySpanItems_MixedCalendarRecurringEvents()
    {
        Assert.Equal(
            ["Ofir's birthday", "Alex's birthday"],
            CalendarViewContent.AllDayDaySpanItems(new EventCollection(_mixedCalendarRecurringEvents),
                    _startDateGregorian, _endDateGregorian, EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayDaySpanItems_EventStartingBeforeAndEndingAfterSpan_IsIncluded()
    {
        var vacation = new AllDayEvent(
            "Vacation",
            "",
            new LocalDate(2026, 9, 1, CalendarSystem.Gregorian),
            new LocalDate(2026, 9, 30, CalendarSystem.Gregorian)
        );

        var items = CalendarViewContent.AllDayDaySpanItems(new EventCollection([vacation]),
            _startDateGregorian, _endDateGregorian, EasternTime);

        var item = Assert.Single(items);
        Assert.Equal("Vacation", item.Name);
        Assert.Equal(new LocalDate(2026, 9, 1, CalendarSystem.Gregorian), item.StartDate);
        Assert.Equal(new LocalDate(2026, 9, 30, CalendarSystem.Gregorian), item.EndDate);
    }

    [Fact]
    public void TimedDaySpanItems_EventStartingBeforeAndEndingAfterSpan_IsIncludedAsAllDayItem()
    {
        var conference = new TimedEvent(
            "Conference",
            "",
            new LocalDateTime(2026, 9, 10, 9, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime),
            new LocalDateTime(2026, 9, 22, 17, 0, CalendarSystem.Gregorian).InZoneLeniently(EasternTime)
        );

        var items = CalendarViewContent.TimedDaySpanItems(new EventCollection([conference]),
            _startDateGregorian, _endDateGregorian, EasternTime);

        var item = Assert.IsType<AllDayDaySpanItem>(Assert.Single(items));
        Assert.Equal("Conference", item.Name);
    }
}
