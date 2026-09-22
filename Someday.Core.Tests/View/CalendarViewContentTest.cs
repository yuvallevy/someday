using System.Collections.Generic;
using System.Linq;
using NodaTime;
using Someday.Core.EventTypes;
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
            // 2026-09-19 22:00 PT = 2026-09-20 01:00 ET, so outside the week when viewed in ET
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

    [Fact]
    public void TimedEventsForWeek_GregorianOnly_GregorianEasternView()
    {
        Assert.Equal(
            // Event 3 is outside the week in Eastern Time, Event 4 is outside the week in all timezones
            ["Event 1", "Event 2"],
            CalendarViewContent.TimedDaySpanItemsForWeek(new EventCollection(_eventsInGregorianCalendar),
                new LocalDate(2026, 9, 13, CalendarSystem.Gregorian), EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedEventsForWeek_GregorianOnly_GregorianPacificView()
    {
        Assert.Equal(
            ["Event 1", "Event 2", "Event 3"],
            CalendarViewContent.TimedDaySpanItemsForWeek(new EventCollection(_eventsInGregorianCalendar),
                    new LocalDate(2026, 9, 13, CalendarSystem.Gregorian), PacificTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedEventsForWeek_GregorianAndHebrew_GregorianEasternView()
    {
        Assert.Equal(
            ["Event 1", "Event 5", "Event 2", "Event 6"],
            CalendarViewContent.TimedDaySpanItemsForWeek(new EventCollection(_eventsInGregorianCalendar.Union(_eventsInHebrewCalendar)),
                    new LocalDate(2026, 9, 13, CalendarSystem.Gregorian), EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedEventsForWeek_GregorianOnly_HebrewEasternView()
    {
        Assert.Equal(
            ["Event 1", "Event 2"],  // Event 3 is outside the week
            CalendarViewContent.TimedDaySpanItemsForWeek(new EventCollection(_eventsInGregorianCalendar),
                    new LocalDate(5787, 1, 2, CalendarSystem.HebrewCivil), EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void TimedEventsForWeek_GregorianAndHebrew_HebrewEasternView()
    {
        Assert.Equal(
            ["Event 1", "Event 5", "Event 2", "Event 6"],
            CalendarViewContent.TimedDaySpanItemsForWeek(new EventCollection(_eventsInGregorianCalendar.Union(_eventsInHebrewCalendar)),
                    new LocalDate(5787, 1, 2, CalendarSystem.HebrewCivil), EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayEventsForWeek_GregorianOnly_GregorianEasternView()
    {
        Assert.Equal(
            ["Event A", "Event B"],
            CalendarViewContent.AllDayDaySpanItemsForWeek(new EventCollection(_eventsInGregorianCalendar),
                    new LocalDate(2026, 9, 13, CalendarSystem.Gregorian), EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayEventsForWeek_GregorianAndHebrew_GregorianEasternView()
    {
        Assert.Equal(
            ["Event A", "Event C", "Event B"],
            CalendarViewContent.AllDayDaySpanItemsForWeek(
                    new EventCollection(_eventsInGregorianCalendar.Union(_eventsInHebrewCalendar)),
                    new LocalDate(2026, 9, 13, CalendarSystem.Gregorian), EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }

    [Fact]
    public void AllDayEventsForWeek_GregorianOnly_HebrewEasternView()
    {
        Assert.Equal(
            ["Event A", "Event B"],
            CalendarViewContent.AllDayDaySpanItemsForWeek(new EventCollection(_eventsInGregorianCalendar),
                    new LocalDate(5787, 1, 2, CalendarSystem.HebrewCivil), EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }
    
    [Fact]
    public void AllDayEventsForWeek_GregorianAndHebrew_HebrewEasternView()
    {
        Assert.Equal(
            ["Event A", "Event C", "Event B"],
            CalendarViewContent.AllDayDaySpanItemsForWeek(
                    new EventCollection(_eventsInGregorianCalendar.Union(_eventsInHebrewCalendar)),
                    new LocalDate(5787, 1, 2, CalendarSystem.HebrewCivil), EasternTime)
                .Select(evt => evt.Name).ToList()
        );
    }
}