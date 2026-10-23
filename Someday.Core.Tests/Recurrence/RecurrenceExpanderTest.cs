using System.Collections.Generic;
using System.Linq;
using NodaTime;
using Someday.Core.Recurrence;

namespace Someday.Core.Tests.Recurrence;

public class RecurrenceExpanderTest
{
    [Fact]
    public void ExpandRule_ReturnsExpectedDates()
    {
        var rule = new RecurrenceRule { Frequency = Frequency.Daily, Interval = 1 };
        var firstDate = new LocalDate(2026, 10, 22);
        var stopAfter = new LocalDate(2026, 10, 29);

        var result = RecurrenceExpander.ExpandRule(rule, firstDate, stopAfter).ToList();

        List<LocalDate> expected =
        [
            new(2026, 10, 22),
            new(2026, 10, 23),
            new(2026, 10, 24),
            new(2026, 10, 25),
            new(2026, 10, 26),
            new(2026, 10, 27),
            new(2026, 10, 28),
            new(2026, 10, 29)
        ];
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ExpandRule_StopsAfterCount()
    {
        var rule = new RecurrenceRule
        {
            Frequency = Frequency.Daily,
            Interval = 1,
            Count = 3
        };
        var firstDate = new LocalDate(2026, 10, 22);
        var stopAfter = new LocalDate(2026, 10, 29);

        var result = RecurrenceExpander.ExpandRule(rule, firstDate, stopAfter).ToList();

        List<LocalDate> expected = [new(2026, 10, 22), new(2026, 10, 23), new(2026, 10, 24)];
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ExpandRule_Skips29thWhenSkipModeIsOmit()
    {
        var rule = new RecurrenceRule { Frequency = Frequency.Monthly, Interval = 1, ByMonthDay = [29] };
        var firstDate = new LocalDate(2027, 1, 29);
        var stopAfter = new LocalDate(2027, 4, 30);

        var result = RecurrenceExpander.ExpandRule(rule, firstDate, stopAfter).ToList();

        List<LocalDate> expected =
        [
            new(2027, 1, 29),
            // no 2/29 in 2027
            new(2027, 3, 29),
            new(2027, 4, 29)
        ];
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ExpandRule_Shifts29thWhenSkipModeIsForward()
    {
        var rule = new RecurrenceRule
        {
            Frequency = Frequency.Monthly,
            Interval = 1,
            ByMonthDay = [29],
            Skip = SkipMode.Forward,
            Scale = CalendarSystem.Gregorian
        };
        var firstDate = new LocalDate(2027, 1, 29);
        var stopAfter = new LocalDate(2027, 4, 30);

        var result = RecurrenceExpander.ExpandRule(rule, firstDate, stopAfter).ToList();

        List<LocalDate> expected =
        [
            new(2027, 1, 29),
            new(2027, 3, 1),
            new(2027, 3, 29),
            new(2027, 4, 29)
        ];
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ExpandRule_Shifts29thWhenSkipModeIsBackward()
    {
        var rule = new RecurrenceRule
        {
            Frequency = Frequency.Monthly,
            Interval = 1,
            ByMonthDay = [29],
            Skip = SkipMode.Backward,
            Scale = CalendarSystem.Gregorian
        };
        var firstDate = new LocalDate(2027, 1, 29);
        var stopAfter = new LocalDate(2027, 4, 30);

        var result = RecurrenceExpander.ExpandRule(rule, firstDate, stopAfter).ToList();

        List<LocalDate> expected =
        [
            new(2027, 1, 29),
            new(2027, 2, 28),
            new(2027, 3, 29),
            new(2027, 4, 29)
        ];
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ExpandRule_ComplexExpressionGregorian()
    {
        // US Election Day (first Tuesday after November 1st) every 4 years
        var rule = new RecurrenceRule
        {
            Frequency = Frequency.Yearly,
            Interval = 4,
            ByMonth = [new RScaleMonth(11)],
            ByDay = [new WeekdayNum(IsoDayOfWeek.Tuesday)],
            ByMonthDay = [2, 3, 4, 5, 6, 7, 8],
            Scale = CalendarSystem.Gregorian
        };
        var firstDate = new LocalDate(2024, 11, 5);
        var stopAfter = new LocalDate(2040, 11, 30);

        var result = RecurrenceExpander.ExpandRule(rule, firstDate, stopAfter).ToList();

        List<LocalDate> expected =
        [
            new(2024, 11, 5),
            new(2028, 11, 7),
            new(2032, 11, 2),
            new(2036, 11, 4),
            new(2040, 11, 6)
        ];
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ExpandRule_SkipLeapMonth_Omit()
    {
        // Purim Katan - 14th of Adar I in leap years in the Hebrew calendar; skipped in common years
        var rule = new RecurrenceRule
        {
            Frequency = Frequency.Yearly,
            Interval = 1,
            ByMonth = [new RScaleMonth(5, IsLeap: true)],  // equivalent to "5L" in RRULE format
            ByMonthDay = [14],
            Skip = SkipMode.Omit,
            Scale = CalendarSystem.HebrewCivil
        };
        var firstDate = new LocalDate(5782, 6, 14, CalendarSystem.HebrewCivil);
        var stopAfter = new LocalDate(5790, 6, 14, CalendarSystem.HebrewCivil);

        var result = RecurrenceExpander.ExpandRule(rule, firstDate, stopAfter).ToList();

        List<LocalDate> expected =
        [
            new(2022, 2, 15),
            new(2024, 2, 23),
            new(2027, 2, 21),
            new(2030, 2, 17),
        ];
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ExpandRule_SkipLeapMonth_Forward()
    {
        // My birthday is in the leap month :) but alas, I age every year
        var rule = new RecurrenceRule
        {
            Frequency = Frequency.Yearly,
            Interval = 1,
            ByMonth = [new RScaleMonth(5, IsLeap: true)],
            ByMonthDay = [7],
            Skip = SkipMode.Forward,
            Scale = CalendarSystem.HebrewCivil
        };
        var firstDate = new LocalDate(5757, 6, 7, CalendarSystem.HebrewCivil);
        var stopAfter = new LocalDate(5766, 6, 7, CalendarSystem.HebrewCivil);

        var result = RecurrenceExpander.ExpandRule(rule, firstDate, stopAfter).ToList();

        List<LocalDate> expected =
        [
            new(1997, 2, 14),
            new(1998, 3, 5),
            new(1999, 2, 23),
            new(2000, 2, 13),
            new(2001, 3, 2),
            new(2002, 2, 19),
            new(2003, 2, 9),
            new(2004, 2, 29),
            new(2005, 2, 16),
            new(2006, 3, 7)
        ];
        Assert.Equal(expected, result);
    }
}
