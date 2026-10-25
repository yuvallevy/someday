using System.Collections.Generic;
using System.Linq;
using NodaTime;
using NodaTime.Text;
using Someday.Core.EventTypes;
using Someday.Core.Recurrence;

namespace Someday.Core.Tests.Recurrence;

public class RecurrenceExpanderTest
{
    private static readonly DateTimeZone EasternTime = DateTimeZoneProviders.Tzdb["America/New_York"];
    private static readonly LocalDatePattern BasicIsoDate = LocalDatePattern.CreateWithInvariantCulture("yyyyMMdd");

    public static TheoryData<string, string, string> GregorianCases => new()
    {
        { "FREQ=DAILY;COUNT=10", "20260128", "20260128 20260129 20260130 20260131 20260201 20260202 20260203 20260204 20260205 20260206" },
        { "FREQ=DAILY;INTERVAL=3;COUNT=10", "20260128", "20260128 20260131 20260203 20260206 20260209 20260212 20260215 20260218 20260221 20260224" },
        { "FREQ=DAILY;BYMONTHDAY=-1;COUNT=5", "20260131", "20260131 20260228 20260331 20260430 20260531" },
        { "FREQ=DAILY;BYMONTH=1;BYDAY=MO;COUNT=6", "20260105", "20260105 20260112 20260119 20260126 20270104 20270111" },
        { "FREQ=WEEKLY;BYDAY=MO,WE,FR;COUNT=12", "20261019", "20261019 20261021 20261023 20261026 20261028 20261030 20261102 20261104 20261106 20261109 20261111 20261113" },
        { "FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;WKST=SU;COUNT=10", "20261020", "20261020 20261022 20261103 20261105 20261117 20261119 20261201 20261203 20261215 20261217" },
        { "FREQ=WEEKLY;INTERVAL=2;COUNT=4;BYDAY=TU,SU;WKST=MO", "19970805", "19970805 19970810 19970819 19970824" },
        { "FREQ=WEEKLY;INTERVAL=2;COUNT=4;BYDAY=TU,SU;WKST=SU", "19970805", "19970805 19970817 19970819 19970831" },
        { "FREQ=WEEKLY;UNTIL=20261231", "20261104", "20261104 20261111 20261118 20261125 20261202 20261209 20261216 20261223 20261230" },
        { "FREQ=MONTHLY;BYMONTHDAY=31;COUNT=8", "20260131", "20260131 20260331 20260531 20260731 20260831 20261031 20261231 20270131" },
        { "FREQ=MONTHLY;BYMONTHDAY=-1;COUNT=8", "20260131", "20260131 20260228 20260331 20260430 20260531 20260630 20260731 20260831" },
        { "FREQ=MONTHLY;BYDAY=2TU;COUNT=8", "20260113", "20260113 20260210 20260310 20260414 20260512 20260609 20260714 20260811" },
        { "FREQ=MONTHLY;BYDAY=-1FR;COUNT=8", "20260130", "20260130 20260227 20260327 20260424 20260529 20260626 20260731 20260828" },
        { "FREQ=MONTHLY;BYDAY=FR;BYMONTHDAY=13;COUNT=5", "20260213", "20260213 20260313 20261113 20270813 20281013" },
        { "FREQ=MONTHLY;BYDAY=MO,TU,WE,TH,FR;BYSETPOS=-1;COUNT=8", "20260130", "20260130 20260227 20260331 20260430 20260529 20260630 20260731 20260831" },
        { "FREQ=MONTHLY;INTERVAL=2;BYMONTHDAY=1,15;UNTIL=20261231", "20260101", "20260101 20260115 20260301 20260315 20260501 20260515 20260701 20260715 20260901 20260915 20261101 20261115" },
        { "FREQ=MONTHLY;BYMONTH=3,6;BYMONTHDAY=10;COUNT=4", "20260310", "20260310 20260610 20270310 20270610" },
        { "FREQ=YEARLY;COUNT=5", "20240229", "20240229 20280229 20320229 20360229 20400229" },
        { "FREQ=YEARLY;BYMONTH=1,7;COUNT=6", "20260115", "20260115 20260715 20270115 20270715 20280115 20280715" },
        { "FREQ=YEARLY;BYMONTH=11;BYDAY=4TH;COUNT=5", "20261126", "20261126 20271125 20281123 20291122 20301128" },
        { "FREQ=YEARLY;BYDAY=20MO;COUNT=4", "20260518", "20260518 20270517 20280515 20290514" },
        { "FREQ=YEARLY;BYMONTHDAY=1;COUNT=6", "20260101", "20260101 20260201 20260301 20260401 20260501 20260601" },
        { "FREQ=YEARLY;INTERVAL=2;BYMONTH=3;BYDAY=-1SU;COUNT=4", "20260329", "20260329 20280326 20300331 20320328" },
    };

    [Theory]
    [MemberData(nameof(GregorianCases))]
    public void Expand_GregorianRules_MatchDateutil(string ruleString, string start, string expected)
    {
        Assert.Equal(expected, string.Join(' ', ExpandToIsoStrings(RRuleParser.Parse(ruleString), start)));
    }

    // RFC 7529 §4.3.3: an anniversary on 7 Adar I (happy birthday, me!) falls on 7 Adar in common years.
    // Alas, I continue to age despite having been born in the leap month.
    [Fact]
    public void Expand_HebrewYearlyInAdarI_Forward()
    {
        Assert.Equal(
            ["19970214", "19980305", "19990223", "20000213", "20010302"],
            ExpandToIsoStrings(new RecurrenceRule
            {
                Frequency = Frequency.Yearly, Scale = CalendarSystem.HebrewCivil,
                ByMonth = [new RScaleMonth(5, true)], ByMonthDay = [7], Skip = SkipMode.Forward,
                Count = 5
            }, "19970214"));
    }

    // Purim Katan is celebrated on 14 Adar I in leap years, but is not observed at all in common years.
    // (Purim itself is celebrated on 14 Adar II = 14 Adar in common years.)
    [Fact]
    public void Expand_HebrewYearlyInAdarI_Omit()
    {
        Assert.Equal(
            ["19970221", "20000220", "20030216", "20050223", "20080220"],
            ExpandToIsoStrings(new RecurrenceRule
            {
                Frequency = Frequency.Yearly, Scale = CalendarSystem.HebrewCivil,
                ByMonth = [new RScaleMonth(5, true)], ByMonthDay = [14], Skip = SkipMode.Omit,
                Count = 5
            }, "19970221"));
    }

    // Occasions falling in Adar in common years are shifted to Adar II, not Adar I, in leap years.
    [Fact]
    public void Expand_HebrewYearlyInAdar_FallsInAdarIIInLeapYears()
    {
        var dates = ExpandYearly(new LocalDate(5786, 6, 14, CalendarSystem.HebrewCivil),
            new RecurrenceRule { Frequency = Frequency.Yearly, Scale = CalendarSystem.HebrewCivil, Count = 3 });
        Assert.Equal(
            [
                new LocalDate(5786, 6, 14, CalendarSystem.HebrewCivil), // Adar
                new LocalDate(5787, 7, 14, CalendarSystem.HebrewCivil), // Adar II (NodaTime numbering)
                new LocalDate(5788, 6, 14, CalendarSystem.HebrewCivil) // Adar
            ],
            dates);
    }

    [Fact]
    public void Expand_HebrewMonthly_CountsBothAdars()
    {
        var dates = ExpandYearly(new LocalDate(5787, 5, 1, CalendarSystem.HebrewCivil),
            new RecurrenceRule { Frequency = Frequency.Monthly, Scale = CalendarSystem.HebrewCivil, Count = 4 });
        Assert.Equal(
            [5, 6, 7, 8], // Shevat, Adar I, Adar II, Nisan
            dates.Select(date => date.Month));
    }

    [Theory]
    [InlineData(SkipMode.Omit)]
    [InlineData(SkipMode.Backward)]
    [InlineData(SkipMode.Forward)]
    public void Expand_Hebrew30Heshvan(SkipMode skip)
    {
        var hebrew = CalendarSystem.HebrewCivil;
        var firstYear = Enumerable.Range(5786, 10).First(year => hebrew.GetDaysInMonth(year, 2) == 30);
        var rule = new RecurrenceRule
        {
            Frequency = Frequency.Yearly, Scale = CalendarSystem.HebrewCivil, Skip = skip,
            Until = new RecurrenceUntil.Date(new LocalDate(2100, 1, 1, CalendarSystem.Gregorian))
        };

        var expected = Enumerable.Range(firstYear, 20)
            .Select(year => hebrew.GetDaysInMonth(year, 2) == 30
                ? new LocalDate(year, 2, 30, hebrew)
                : skip switch
                {
                    SkipMode.Backward => new LocalDate(year, 2, 29, hebrew),
                    SkipMode.Forward => new LocalDate(year, 3, 1, hebrew),
                    _ => (LocalDate?)null
                })
            .OfType<LocalDate>()
            .ToList();

        Assert.Equal(expected, ExpandYearly(new LocalDate(firstYear, 2, 30, hebrew), rule).Take(expected.Count));
    }

    // RFC 7529 §4.3.4: a February 29 occasion, with each SKIP mode.
    [Theory]
    // Leap babies differ in whether they prefer to shift their birthday backward or forward.
    [InlineData(SkipMode.Forward, "20120229 20130301 20140301 20150301 20160229 20170301")]
    [InlineData(SkipMode.Backward, "20120229 20130228 20140228 20150228 20160229 20170228")]
    // In contrast, wishing someone a happy leap day is something you only want to do on February 29th itself.
    [InlineData(SkipMode.Omit, "20120229 20160229 20200229 20240229 20280229 20320229")]
    public void Expand_Rfc7529GregorianLeapDay(SkipMode skip, string expected)
    {
        Assert.Equal(expected,
            string.Join(' ',
                ExpandToIsoStrings(
                    new RecurrenceRule
                        { Frequency = Frequency.Yearly, Scale = CalendarSystem.Gregorian, Skip = skip, Count = 6 },
                    "20120229")));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(2)]
    public void Expand_IslamicYearlyWithDayOffset_FollowsTheUsersReckoning(int dayOffset)
    {
        // The user's 1 Ramadan is the day whose display date (Umm al-Qura date + offset) is 1 Ramadan.
        var ummAlQura = CalendarSystem.UmAlQura;
        var calendar = new CalendarVariant(ummAlQura, dayOffset);
        var start = new LocalDate(1448, 9, 1, ummAlQura).PlusDays(-dayOffset);

        var dates = ExpandYearly(start,
            new RecurrenceRule
                { Frequency = Frequency.Yearly, Scale = CalendarSystem.UmAlQura, Count = 5, DayOffset = dayOffset });

        Assert.Equal(
            Enumerable.Range(1448, 5).Select(year => new LocalDate(year, 9, 1, ummAlQura)),
            dates.Select(calendar.DisplayDate));
    }

    [Fact]
    public void Expand_UmmAlQura_BeyondTheCalendarsRange_ReturnsNothingInsteadOfThrowing()
    {
        var start = new LocalDate(1448, 9, 1, CalendarSystem.UmAlQura);
        var primary = new AllDayEvent("Ramadan", "", start, start)
        {
            Recurrence = new Recurrence<AllDayEvent>(new RecurrenceSet(new RecurrenceRule { Frequency = Frequency.Yearly, Scale = CalendarSystem.UmAlQura }))
        };

        Assert.Empty(RecurrenceExpander.Expand(primary, new LocalDate(2300, 1, 1), new LocalDate(2300, 12, 31)));
    }

    [Fact]
    public void Expand_Islamic30thOfEveryMonth()
    {
        // In the tabular Islamic calendar, odd months have 30 days and even months 29 (except month 12 in leap years).
        var islamic = CalendarSystem.IslamicBcl;
        var start = new LocalDate(1448, 1, 30, islamic);

        var backward = ExpandYearly(start, new RecurrenceRule
        {
            Frequency = Frequency.Monthly, Scale = CalendarSystem.IslamicBcl, ByMonthDay =
                [30],
            Skip = SkipMode.Backward, Count = 12
        });
        Assert.Equal(
            Enumerable.Range(1, 12).Select(month => new LocalDate(1448, month, month % 2 == 1 ? 30 : 29, islamic)),
            backward);

        var omit = ExpandYearly(start, new RecurrenceRule
        {
            Frequency = Frequency.Monthly, Scale = CalendarSystem.IslamicBcl, ByMonthDay = [30], Count = 6
        });
        Assert.Equal([1, 3, 5, 7, 9, 11], omit.Select(date => date.Month));
    }

    [Fact]
    public void Expand_PersianLeapDay()
    {
        var persian = CalendarSystem.PersianAstronomical;
        var firstYear = Enumerable.Range(1400, 10).First(year => persian.GetDaysInMonth(year, 12) == 30);
        var expected = Enumerable.Range(firstYear, 8)
            .Select(year => new LocalDate(year, 12, persian.GetDaysInMonth(year, 12), persian));

        Assert.Equal(expected,
            ExpandYearly(new LocalDate(firstYear, 12, 30, persian),
                new RecurrenceRule
                {
                    Frequency = Frequency.Yearly, Scale = CalendarSystem.PersianAstronomical, Skip = SkipMode.Backward,
                    Count = 8
                }));
    }

    [Fact]
    public void Expand_AllDayEvent_AppliesExdatesAndOverrides()
    {
        var start = new LocalDate(2026, 9, 1);
        var moved = new AllDayEvent("Moved", "", new LocalDate(2026, 9, 9), new LocalDate(2026, 9, 9));
        var primary = new AllDayEvent("Weekly", "", start, start)
        {
            Recurrence = new Recurrence<AllDayEvent>(
                new RecurrenceSet(new RecurrenceRule { Frequency = Frequency.Weekly, Count = 6 }, [new LocalDate(2026, 9, 3)], [new LocalDate(2026, 9, 29)]),
                new Dictionary<LocalDate, AllDayEvent>
                {
                    [new LocalDate(2026, 9, 8)] = moved,
                    [new LocalDate(2026, 9, 15)] = null,
                })
        };

        var occurrences = RecurrenceExpander.Expand(primary, new LocalDate(2026, 9, 1), new LocalDate(2026, 10, 31))
            .OrderBy(evt => evt.StartDate)
            .ToList();

        Assert.Equal(
            ["20260901", "20260903", "20260909", "20260922", "20261006"],
            occurrences.Select(evt => BasicIsoDate.Format(evt.StartDate)));
        Assert.Equal("Moved", occurrences[2].Name);
        Assert.All(occurrences, evt => Assert.Null(evt.Recurrence));
    }

    [Fact]
    public void Expand_SetWithoutRule_UsesFirstDateAndExtraDates()
    {
        var start = new LocalDate(2026, 9, 1);
        var master = new AllDayEvent("Explicit dates", "", start, start)
        {
            Recurrence = new Recurrence<AllDayEvent>(new RecurrenceSet(
                null,
                [new LocalDate(2026, 9, 17), new LocalDate(2026, 10, 2), new LocalDate(2026, 10, 20)],
                [new LocalDate(2026, 10, 2)]))
        };

        var occurrences = RecurrenceExpander.Expand(master, new LocalDate(2026, 9, 1), new LocalDate(2026, 10, 31));

        Assert.Equal(
            ["20260901", "20260917", "20261020"],
            occurrences.Select(evt => BasicIsoDate.Format(evt.StartDate)).Order());
    }

    [Fact]
    public void Expand_MultiDayAllDayEvent_KeepsLength()
    {
        var primary = new AllDayEvent("Trip", "", new LocalDate(2026, 1, 30), new LocalDate(2026, 2, 1))
        {
            Recurrence = new Recurrence<AllDayEvent>(new RecurrenceSet(new RecurrenceRule { Frequency = Frequency.Monthly, Count = 3 }))
        };

        // The March occurrence starts before the range but is still visible in it.
        var occurrences = RecurrenceExpander.Expand(primary, new LocalDate(2026, 4, 1), new LocalDate(2026, 4, 15))
            .ToList();

        var march = Assert.Single(occurrences);
        Assert.Equal(new LocalDate(2026, 3, 30), march.StartDate);
        Assert.Equal(new LocalDate(2026, 4, 1), march.EndDate);
    }

    [Fact]
    public void Expand_TimedEvent_KeepsWallClockTimeAcrossDst()
    {
        var primary = WeeklyNineAm(new RecurrenceRule { Frequency = Frequency.Weekly, Count = 3 });

        var occurrences = RecurrenceExpander.Expand(primary, new LocalDate(2026, 10, 1), new LocalDate(2026, 11, 30))
            .ToList();

        Assert.Equal(3, occurrences.Count);
        Assert.All(occurrences, evt => Assert.Equal(new LocalTime(9, 0), evt.StartTime.TimeOfDay));
        Assert.All(occurrences,
            evt => Assert.Equal(Duration.FromHours(1), evt.EndTime.ToInstant() - evt.StartTime.ToInstant()));
        // DST ends on 2026-11-01, so the second occurrence is 7 days and 1 hour after the first.
        Assert.Equal(Duration.FromDays(7) + Duration.FromHours(1),
            occurrences[1].StartInstant - occurrences[0].StartInstant);
    }

    [Fact]
    public void Expand_TimedEvent_UntilIncludesInstantExactlyAtUntil()
    {
        var primary = WeeklyNineAm(new RecurrenceRule
        {
            Frequency = Frequency.Weekly, Until = new RecurrenceUntil.Moment(Instant.FromUtc(2026, 11, 02, 14, 0, 0))
        });
        var occurrences = RecurrenceExpander.Expand(primary, new LocalDate(2026, 10, 1), new LocalDate(2026, 12, 31));
        Assert.Equal(2, occurrences.Count());
    }

    [Fact]
    public void Expand_TimedEvent_UntilExcludesInstantAfterUntil()
    {
        var primary = WeeklyNineAm(new RecurrenceRule
        {
            Frequency = Frequency.Weekly, Until = new RecurrenceUntil.Moment(Instant.FromUtc(2026, 11, 02, 13, 59, 59))
        });
        var occurrences = RecurrenceExpander.Expand(primary, new LocalDate(2026, 10, 1), new LocalDate(2026, 12, 31));
        Assert.Single(occurrences);
    }

    [Fact]
    public void Expand_OnlyReturnsOccurrencesNearTheRange()
    {
        var primary = new AllDayEvent("Daily", "", new LocalDate(2000, 1, 1), new LocalDate(2000, 1, 1))
        {
            Recurrence = new Recurrence<AllDayEvent>(new RecurrenceSet(new RecurrenceRule { Frequency = Frequency.Daily }))
        };

        var occurrences = RecurrenceExpander.Expand(primary, new LocalDate(2026, 9, 13), new LocalDate(2026, 9, 19))
            .ToList();

        Assert.InRange(occurrences.Count, 7, 7 + 4);
        Assert.All(occurrences,
            evt => Assert.InRange(evt.StartDate, new LocalDate(2026, 9, 11), new LocalDate(2026, 9, 21)));
    }

    private static TimedEvent WeeklyNineAm(RecurrenceRule rule) => new(
        "Standup", "",
        new LocalDateTime(2026, 10, 26, 9, 0).InZoneLeniently(EasternTime),
        new LocalDateTime(2026, 10, 26, 10, 0).InZoneLeniently(EasternTime))
    {
        Recurrence = new Recurrence<TimedEvent>(new RecurrenceSet(rule))
    };

    /// <summary>
    /// Expands a COUNT- or UNTIL-bounded rule over the next 100 years (Umm al-Qura ends around 2174 CE),
    /// returning dates in the start date's calendar.
    /// </summary>
    private static List<LocalDate> ExpandYearly(LocalDate start, RecurrenceRule rule)
    {
        var primary = new AllDayEvent("Event", "", start, start)
        {
            Recurrence = new Recurrence<AllDayEvent>(new RecurrenceSet(rule))
        };
        return RecurrenceExpander.Expand(primary, start, start.WithCalendar(CalendarSystem.Iso).PlusYears(100))
            .Select(evt => evt.StartDate)
            .Where(date => date >= start)
            .OrderBy(date => date)
            .ToList();
    }

    /// <summary>
    /// Returns strings corresponding to recurrence dates starting at the given start date following the given rule.
    /// Note that ISO here refers to the ISO calendar system (equivalent to the Gregorian calendar),
    /// not the ISO date format.
    /// </summary>
    private static List<string> ExpandToIsoStrings(RecurrenceRule rule, string start) =>
        ExpandYearly(BasicIsoDate.Parse(start).Value.WithCalendar(CalendarSystem.Gregorian), rule)
            .Select(date => BasicIsoDate.Format(date.WithCalendar(CalendarSystem.Iso)))
            .ToList();
}
