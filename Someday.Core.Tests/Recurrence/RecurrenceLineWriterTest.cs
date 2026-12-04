using NodaTime;
using Someday.Core.Recurrence;

namespace Someday.Core.Tests.Recurrence;

public class RecurrenceLineWriterTest
{
    private static readonly DateTimeZone EasternTime = DateTimeZoneProviders.Tzdb["America/New_York"];

    // Monday 2026-11-02, 9:00 in New York
    private static readonly ZonedDateTime NineAmStart = new LocalDateTime(2026, 11, 2, 9, 0).InZoneLeniently(EasternTime);

    [Fact]
    public void Write_TimedEventSet_ParsesBackToAnEqualSet()
    {
        var set = RecurrenceLineParser.ParseForTimedEvent(
            [
                "RRULE:FREQ=WEEKLY;BYDAY=MO;COUNT=10",
                "RDATE;TZID=America/New_York:20261104T090000",
                "EXDATE;TZID=America/New_York:20261109T090000,20261116T090000"
            ],
            NineAmStart);

        var lines = RecurrenceLineWriter.Write(set);

        Assert.Equal(
            [
                "RRULE:FREQ=WEEKLY;COUNT=10;BYDAY=MO",
                "RDATE;VALUE=DATE:20261104",
                "EXDATE;VALUE=DATE:20261109,20261116"
            ],
            lines);
        Assert.Equal(set, RecurrenceLineParser.ParseForTimedEvent(lines, NineAmStart));
    }

    [Fact]
    public void Write_AllDayRScaleSet_ParsesBackToAnEqualSet()
    {
        // Annually on 8 Adar I
        var set = RecurrenceLineParser.ParseForAllDayEvent(
            ["RRULE:RSCALE=HEBREW;FREQ=YEARLY;BYMONTH=5L;BYMONTHDAY=8;SKIP=FORWARD"]);

        var lines = RecurrenceLineWriter.Write(set);

        Assert.Equal(["RRULE:RSCALE=HEBREW;FREQ=YEARLY;BYMONTH=5L;BYMONTHDAY=8;SKIP=FORWARD"], lines);
        Assert.Equal(set, RecurrenceLineParser.ParseForAllDayEvent(lines));
    }

    [Fact]
    public void Write_HebrewDates_AreWrittenInGregorian()
    {
        // 14 Adar I 5787 (NodaTime civil month 6 of a leap year) is 21 February 2027
        var set = new RecurrenceSet(null, [], [new LocalDate(5787, 6, 14, CalendarSystem.HebrewCivil)]);

        Assert.Equal(["EXDATE;VALUE=DATE:20270221"], RecurrenceLineWriter.Write(set));
    }
}
