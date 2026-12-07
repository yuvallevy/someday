using NodaTime;

namespace Someday.Storage.Tests;

public class CalendarDateFormatTest
{
    private static readonly CalendarSystem Hebrew = CalendarSystem.HebrewCivil;

    // 5787 is a Hebrew leap year (13 months); 5786 is a common year (12 months).
    // NodaTime's civil numbering shifts every month from Adar on in a leap year; RSCALE numbering doesn't.
    [Theory]
    [InlineData(5787, 6, 14, "5787-05L-14")] // 14 Adar I
    [InlineData(5787, 7, 14, "5787-06-14")] // 14 Adar II
    [InlineData(5787, 8, 15, "5787-07-15")] // 15 Nisan
    [InlineData(5787, 13, 1, "5787-12-01")] // 1 Elul
    [InlineData(5786, 6, 14, "5786-06-14")] // 14 Adar
    [InlineData(5786, 7, 15, "5786-07-15")] // 15 Nisan
    [InlineData(5786, 12, 1, "5786-12-01")] // 1 Elul
    public void HebrewDates_UseRScaleMonths(int year, int civilMonth, int day, string expected)
    {
        var date = new LocalDate(year, civilMonth, day, Hebrew);

        Assert.Equal(expected, CalendarDateFormat.FormatDate(date));
    }

    [Fact]
    public void Gregorian_IsReadBackAsCalendarSystemIso()
    {
        var date = new LocalDate(2026, 11, 3, CalendarSystem.Gregorian);

        Assert.Equal("GREGORIAN", CalendarDateFormat.NameOf(CalendarSystem.Gregorian));
        Assert.Equal("2026-11-03", CalendarDateFormat.FormatDate(date));
        Assert.Same(CalendarSystem.Iso, CalendarDateFormat.CalendarOf("GREGORIAN"));
    }

    [Fact]
    public void PersianVariantsWithoutTheirOwnName_AreRefused()
    {
        Assert.Throws<NotSupportedException>(() => CalendarDateFormat.NameOf(CalendarSystem.PersianSimple));
        Assert.Throws<NotSupportedException>(() => CalendarDateFormat.NameOf(CalendarSystem.PersianArithmetic));
        Assert.Throws<NotSupportedException>(() =>
            CalendarDateFormat.FormatDate(new LocalDate(1405, 1, 1, CalendarSystem.PersianSimple)));
    }
}
