using System;
using NodaTime;
using NodaTime.Calendars;
using Someday.Core.Recurrence;

namespace Someday.Core.Tests.Recurrence;

public class RScaleTest
{
    [Fact]
    public void NameOf_MapsCalendarsUsedByTheApp()
    {
        Assert.Equal("GREGORIAN", RScale.NameOf(CalendarSystem.Gregorian));
        Assert.Equal("GREGORIAN", RScale.NameOf(CalendarSystem.Iso));
        Assert.Equal("HEBREW", RScale.NameOf(CalendarSystem.HebrewCivil));
        Assert.Equal("ISLAMIC-TBLA", RScale.NameOf(CalendarSystem.IslamicBcl));
        Assert.Equal("ISLAMIC-UMALQURA", RScale.NameOf(CalendarSystem.UmAlQura));
        Assert.Equal("ISLAMIC-CIVIL",
            RScale.NameOf(CalendarSystem.GetIslamicCalendar(IslamicLeapYearPattern.Base16, IslamicEpoch.Civil)));
        Assert.Equal("PERSIAN", RScale.NameOf(CalendarSystem.PersianAstronomical));
    }

    [Fact]
    public void NameOf_UnsupportedCalendar_Throws()
    {
        Assert.Throws<NotSupportedException>(() => RScale.NameOf(CalendarSystem.Julian));
        Assert.Throws<NotSupportedException>(() => RScale.NameOf(CalendarSystem.HebrewScriptural));
    }

    [Fact]
    public void CalendarOf_IsCaseInsensitiveAndReturnsTheAppsVariants()
    {
        Assert.Equal(CalendarSystem.HebrewCivil, RScale.CalendarOf("hebrew"));
        Assert.Equal(CalendarSystem.IslamicBcl, RScale.CalendarOf("ISLAMIC-TBLA"));
        Assert.Equal(CalendarSystem.PersianAstronomical, RScale.CalendarOf("Persian"));
        Assert.Throws<NotSupportedException>(() => RScale.CalendarOf("CHINESE"));
    }

    [Theory]
    // Common year 5786: Tishri (1) ... Shevat (5), Adar (6), Nisan (7) ... Elul (12)
    [InlineData(5786, 1, 1, false)]
    [InlineData(5786, 5, 5, false)]
    [InlineData(5786, 6, 6, false)]
    [InlineData(5786, 7, 7, false)]
    [InlineData(5786, 12, 12, false)]
    // Leap year 5787: Shevat (5), Adar I (5L), Adar II (6), Nisan (7) ... Elul (12)
    [InlineData(5787, 5, 5, false)]
    [InlineData(5787, 6, 5, true)]
    [InlineData(5787, 7, 6, false)]
    [InlineData(5787, 8, 7, false)]
    [InlineData(5787, 13, 12, false)]
    public void MonthOf_HebrewCivil(int year, int nodaTimeMonthNumber, int expectedRScaleMonthNumber, bool expectedIsLeap)
    {
        var rScaleMonth = RScale.MonthOf(new LocalDate(year, nodaTimeMonthNumber, 1, CalendarSystem.HebrewCivil));
        Assert.Equal(expectedRScaleMonthNumber, rScaleMonth.Number);
        Assert.Equal(expectedIsLeap, rScaleMonth.IsLeap);
    }

    [Theory]
    [InlineData(5786, 5, false, 5)]
    [InlineData(5786, 5, true, null)]
    [InlineData(5786, 6, false, 6)]
    [InlineData(5786, 12, false, 12)]
    [InlineData(5787, 5, true, 6)]
    [InlineData(5787, 6, false, 7)]
    [InlineData(5787, 12, false, 13)]
    public void MonthIndex_HebrewCivil(int year, int month, bool isLeap, int? expected)
    {
        Assert.Equal(expected, RScale.MonthIndex(CalendarSystem.HebrewCivil, year, new RScaleMonth(month, isLeap)));
    }

    [Fact]
    public void MonthIndex_LeapMonthNeverExistsOutsideHebrew()
    {
        Assert.Null(RScale.MonthIndex(CalendarSystem.Gregorian, 2024, new RScaleMonth(2, IsLeap: true)));
        Assert.Equal(2, RScale.MonthIndex(CalendarSystem.Gregorian, 2024, new RScaleMonth(2)));
    }
}
