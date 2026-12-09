using System.Globalization;
using NodaTime;
using Someday.Core.View;

namespace Someday.Core.Tests.View;

public class CultureAwareFormatterTest
{
    public CultureAwareFormatterTest()
    {
        // Gregorian month names come from the current culture
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    [Fact]
    public void FormatYearMonthRange_SingleMonth()
    {
        var caption = CultureAwareFormatter.FormatYearMonthRange(Gregorian(2026, 10, 11), Gregorian(2026, 10, 17));

        Assert.Equal("October 2026", caption);
    }

    [Fact]
    public void FormatYearMonthRange_TwoMonthsSameYear()
    {
        var caption = CultureAwareFormatter.FormatYearMonthRange(Gregorian(2026, 10, 25), Gregorian(2026, 11, 1));

        Assert.Equal("October – November 2026", caption);
    }

    [Fact]
    public void FormatYearMonthRange_TwoMonthsDifferentYears()
    {
        var caption = CultureAwareFormatter.FormatYearMonthRange(Gregorian(2026, 12, 27), Gregorian(2027, 1, 2));

        Assert.Equal("December 2026 – January 2027", caption);
    }

    [Fact]
    public void FormatYearMonthRange_HebrewTwoMonthsSameYear()
    {
        var caption = CultureAwareFormatter.FormatYearMonthRange(Hebrew(5787, 1, 28), Hebrew(5787, 2, 4));

        Assert.Equal("Tishri – Heshvan 5787", caption);
    }

    [Fact]
    public void FormatYearMonthRange_HebrewNewYear()
    {
        // Elul is month 12 in the non-leap year 5786
        var caption = CultureAwareFormatter.FormatYearMonthRange(Hebrew(5786, 12, 24), Hebrew(5787, 1, 1));

        Assert.Equal("Elul 5786 – Tishri 5787", caption);
    }

    [Fact]
    public void FormatYearMonthRange_GregorianWeekConvertedToHebrew()
    {
        // Week of Rosh Hashanah 5787: single Gregorian month, but two Hebrew months across a year boundary
        var start = Gregorian(2026, 9, 6).WithCalendar(CalendarSystem.HebrewCivil);
        var end = Gregorian(2026, 9, 12).WithCalendar(CalendarSystem.HebrewCivil);

        Assert.Equal("Elul 5786 – Tishri 5787", CultureAwareFormatter.FormatYearMonthRange(start, end));
    }

    [Fact]
    public void FormatYearMonthRange_IslamicWithDayOffset()
    {
        // With an offset of -1, Umm al-Qura's 1 Ramadan is still in Sha'ban for the user, and their 1 Ramadan is the next day.
        var calendar = new CalendarVariant(CalendarSystem.UmAlQura, dayOffset: -1);
        var ummAlQuraFirstOfRamadan = new LocalDate(1448, 9, 1, CalendarSystem.UmAlQura);

        Assert.Equal("Shaʽban 1448", CultureAwareFormatter.FormatYearMonthRange(
            calendar.DisplayDate(ummAlQuraFirstOfRamadan), calendar.DisplayDate(ummAlQuraFirstOfRamadan)));
        Assert.Equal(new LocalDate(1448, 9, 1, CalendarSystem.UmAlQura),
            calendar.DisplayDate(ummAlQuraFirstOfRamadan.PlusDays(1)));
    }

    [Theory]
    [InlineData(0, 0, "12 AM")]
    [InlineData(8, 0, "8 AM")]
    [InlineData(9, 5, "9:05 AM")]
    [InlineData(12, 0, "12 PM")]
    [InlineData(14, 30, "2:30 PM")]
    public void FormatShortTime_12Hour(int hour, int minute, string expected)
    {
        UseCulture("en-US");

        Assert.Equal(expected, CultureAwareFormatter.FormatShortTime(new LocalTime(hour, minute)));
    }

    [Theory]
    [InlineData(0, 0, "00:00")]
    [InlineData(8, 0, "08:00")]
    [InlineData(9, 5, "09:05")]
    [InlineData(12, 0, "12:00")]
    [InlineData(14, 30, "14:30")]
    public void FormatShortTime_24Hour(int hour, int minute, string expected)
    {
        UseCulture("en-GB");

        Assert.Equal(expected, CultureAwareFormatter.FormatShortTime(new LocalTime(hour, minute)));
    }

    [Fact]
    public void FormatShortTime_24HourNoLeadingZero()
    {
        UseCulture("he-IL");

        Assert.Equal("8:00", CultureAwareFormatter.FormatShortTime(new LocalTime(8, 0)));
    }

    [Theory]
    [InlineData("fr-CA", "08 h 00", "14 h 30")]
    [InlineData("hsb-DE", "8:00 hodź.", "14:30 hodź.")]
    public void Format_24HourWithLiteralH(string culture, string expectedStart, string expectedEnd)
    {
        UseCulture(culture);
        var start = new LocalTime(8, 0);
        var end = new LocalTime(14, 30);

        Assert.Equal(expectedStart, CultureAwareFormatter.FormatShortTime(start));
        Assert.Equal(expectedEnd, CultureAwareFormatter.FormatShortTime(end));
        Assert.Equal($"{expectedStart} – {expectedEnd}", CultureAwareFormatter.FormatTimeRange(start, end));
    }

    [Theory]
    // Both times in the same half of the day: AM/PM shown only once
    [InlineData(9, 15, 10, 45, "9:15 – 10:45 AM")]
    [InlineData(14, 30, 18, 0, "2:30 – 6 PM")]
    [InlineData(0, 0, 11, 59, "12 – 11:59 AM")]
    [InlineData(12, 0, 13, 0, "12 – 1 PM")]
    // Different halves of the day: AM/PM is shown separately for each time
    [InlineData(8, 0, 17, 0, "8 AM – 5 PM")]
    [InlineData(11, 30, 12, 0, "11:30 AM – 12 PM")]
    [InlineData(22, 0, 0, 0, "10 PM – 12 AM")]
    public void FormatTimeRange_12Hour(int startHour, int startMinute, int endHour, int endMinute, string expected)
    {
        UseCulture("en-US");

        Assert.Equal(expected, CultureAwareFormatter.FormatTimeRange(
            new LocalTime(startHour, startMinute), new LocalTime(endHour, endMinute)));
    }

    [Theory]
    [InlineData(9, 15, 10, 45, "09:15 – 10:45")]
    [InlineData(14, 30, 18, 0, "14:30 – 18:00")]
    [InlineData(8, 0, 17, 0, "08:00 – 17:00")]
    [InlineData(22, 0, 0, 0, "22:00 – 00:00")]
    public void FormatTimeRange_24Hour(int startHour, int startMinute, int endHour, int endMinute, string expected)
    {
        UseCulture("en-GB");

        Assert.Equal(expected, CultureAwareFormatter.FormatTimeRange(
            new LocalTime(startHour, startMinute), new LocalTime(endHour, endMinute)));
    }

    [Theory]
    [InlineData("en-US", 2026, 12, 9, "Wed")]
    [InlineData("fr-CA", 1938, 6, 19, "dim.")]
    [InlineData("ar-EG", 1974, 5, 23, "الخميس")]
    [InlineData("he-IL", 1963, 1, 17, "יום ה׳")]
    public void FormatShortWeekday(string culture, int year, int month, int day, string expected)
    {
        UseCulture(culture);

        var date = new LocalDate(year, month, day);
        Assert.Equal(expected, CultureAwareFormatter.FormatShortWeekday(date));
    }

    private static void UseCulture(string name) =>
        CultureInfo.CurrentCulture = new CultureInfo(name, useUserOverride: false);

    private static LocalDate Gregorian(int year, int month, int day) => new(year, month, day, CalendarSystem.Gregorian);

    private static LocalDate Hebrew(int year, int month, int day) => new(year, month, day, CalendarSystem.HebrewCivil);
}
