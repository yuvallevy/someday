using System;
using NodaTime;
using Someday.Core.Recurrence;

namespace Someday.Core.Tests.Recurrence;

public class RecurrenceLineParserTest
{
    private static readonly DateTimeZone EasternTime = DateTimeZoneProviders.Tzdb["America/New_York"];

    // Monday 2026-11-02, 9:00 in New York
    private static readonly ZonedDateTime NineAmStart = new LocalDateTime(2026, 11, 2, 9, 0).InZoneLeniently(EasternTime);

    [Fact]
    public void ParseForTimedEvent_RuleAndExdatesInEventZone()
    {
        var set = RecurrenceLineParser.ParseForTimedEvent(
            ["RRULE:FREQ=WEEKLY;BYDAY=MO", "EXDATE;TZID=America/New_York:20261109T090000,20261116T090000"],
            NineAmStart);

        Assert.Equal(new RecurrenceRule { Frequency = Frequency.Weekly, ByDay = [new WeekdayNum(IsoDayOfWeek.Monday)] }, set.Rule);
        Assert.Equal([new LocalDate(2026, 11, 9), new LocalDate(2026, 11, 16)], set.ExcludedDates);
        Assert.Empty(set.ExtraDates);
    }

    [Fact]
    public void ParseForTimedEvent_UtcAndOtherZoneDateTimesUseTheDateInTheEventZone()
    {
        var set = RecurrenceLineParser.ParseForTimedEvent(
            [
                // 02:00 UTC on the 10th is 21:00 on the 9th in New York
                "EXDATE:20261110T020000Z",
                // 06:00 in Paris on the 23rd is 00:00 in New York on the 23rd
                "EXDATE;TZID=\"Europe/Paris\":20261123T060000"
            ],
            NineAmStart);

        Assert.Null(set.Rule);
        Assert.Equal([new LocalDate(2026, 11, 9), new LocalDate(2026, 11, 23)], set.ExcludedDates);
    }

    [Fact]
    public void ParseForTimedEvent_RdateAtTheEventsTime()
    {
        var set = RecurrenceLineParser.ParseForTimedEvent(
            ["RDATE;TZID=America/New_York:20261204T090000", "RDATE;VALUE=DATE:20261211"], NineAmStart);

        Assert.Equal([new LocalDate(2026, 12, 4), new LocalDate(2026, 12, 11)], set.ExtraDates);
    }

    [Fact]
    public void ParseForAllDayEvent_DateValues()
    {
        var set = RecurrenceLineParser.ParseForAllDayEvent(
            ["RRULE:FREQ=YEARLY", "EXDATE;VALUE=DATE:20271225", "RDATE;VALUE=DATE:20270101"]);

        Assert.Equal(Frequency.Yearly, set.Rule!.Frequency);
        Assert.Equal([new LocalDate(2027, 12, 25)], set.ExcludedDates);
        Assert.Equal([new LocalDate(2027, 1, 1)], set.ExtraDates);
    }

    [Theory]
    [InlineData("RRULE:FREQ=DAILY", "RRULE:FREQ=WEEKLY")]
    [InlineData("EXRULE:FREQ=DAILY")]
    [InlineData("RDATE;VALUE=PERIOD:20261204T090000Z/PT1H")]
    [InlineData("RDATE;TZID=America/New_York:20261204T100000")] // 10:00, but the event starts at 9:00
    [InlineData("RRULE:FREQ=HOURLY")]
    public void ParseForTimedEvent_Unsupported_ThrowsNotSupportedException(params string[] lines)
    {
        Assert.Throws<NotSupportedException>(() => RecurrenceLineParser.ParseForTimedEvent(lines, NineAmStart));
    }

    [Theory]
    [InlineData("RRULE")]
    [InlineData("DTSTART:20261102T090000Z")]
    [InlineData("EXDATE;TZID=Not/AZone:20261109T090000")]
    [InlineData("EXDATE:2026-11-09")]
    public void ParseForTimedEvent_Malformed_ThrowsFormatException(string line)
    {
        Assert.ThrowsAny<FormatException>(() => RecurrenceLineParser.ParseForTimedEvent([line], NineAmStart));
    }
}
