using System.Globalization;
using NodaTime;
using Someday.Core.View;

namespace Someday.Core.Tests.View;

public class CalendarMonthTest
{
    public CalendarMonthTest()
    {
        // Gregorian month names come from the current culture
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    [Fact]
    public void RangeCaption_SingleMonth()
    {
        var caption = CalendarMonth.RangeCaption(Gregorian(2026, 10, 11), Gregorian(2026, 10, 17));

        Assert.Equal("October 2026", caption);
    }

    [Fact]
    public void RangeCaption_TwoMonthsSameYear()
    {
        var caption = CalendarMonth.RangeCaption(Gregorian(2026, 10, 25), Gregorian(2026, 11, 1));

        Assert.Equal("October – November 2026", caption);
    }

    [Fact]
    public void RangeCaption_TwoMonthsDifferentYears()
    {
        var caption = CalendarMonth.RangeCaption(Gregorian(2026, 12, 27), Gregorian(2027, 1, 2));

        Assert.Equal("December 2026 – January 2027", caption);
    }

    [Fact]
    public void RangeCaption_HebrewTwoMonthsSameYear()
    {
        var caption = CalendarMonth.RangeCaption(Hebrew(5787, 1, 28), Hebrew(5787, 2, 4));

        Assert.Equal("Tishri – Heshvan 5787", caption);
    }

    [Fact]
    public void RangeCaption_HebrewNewYear()
    {
        // Elul is month 12 in the non-leap year 5786
        var caption = CalendarMonth.RangeCaption(Hebrew(5786, 12, 24), Hebrew(5787, 1, 1));

        Assert.Equal("Elul 5786 – Tishri 5787", caption);
    }

    [Fact]
    public void RangeCaption_GregorianWeekConvertedToHebrew()
    {
        // Week of Rosh Hashanah 5787: single Gregorian month, but two Hebrew months across a year boundary
        var start = Gregorian(2026, 9, 6).WithCalendar(CalendarSystem.HebrewCivil);
        var end = Gregorian(2026, 9, 12).WithCalendar(CalendarSystem.HebrewCivil);

        Assert.Equal("Elul 5786 – Tishri 5787", CalendarMonth.RangeCaption(start, end));
    }

    [Fact]
    public void MonthName_AllIslamicCalendars()
    {
        Assert.Equal("Ramadan", CalendarMonth.MonthName(new LocalDate(1448, 9, 1, CalendarSystem.UmAlQura)));
        Assert.Equal("Ramadan", CalendarMonth.MonthName(new LocalDate(1448, 9, 1, CalendarVariant.IslamicTabular.System)));
        Assert.Equal("Ramadan", CalendarMonth.MonthName(new LocalDate(1448, 9, 1, CalendarSystem.IslamicBcl)));
    }

    [Fact]
    public void RangeCaption_IslamicWithDayOffset()
    {
        // With an offset of -1, Umm al-Qura's 1 Ramadan is still in Sha'ban for the user, and their 1 Ramadan is the next day.
        var calendar = new CalendarVariant(CalendarSystem.UmAlQura, dayOffset: -1);
        var ummAlQuraFirstOfRamadan = new LocalDate(1448, 9, 1, CalendarSystem.UmAlQura);

        Assert.Equal("Shaʽban 1448", CalendarMonth.RangeCaption(
            calendar.DisplayDate(ummAlQuraFirstOfRamadan), calendar.DisplayDate(ummAlQuraFirstOfRamadan)));
        Assert.Equal(new LocalDate(1448, 9, 1, CalendarSystem.UmAlQura),
            calendar.DisplayDate(ummAlQuraFirstOfRamadan.PlusDays(1)));
    }

    private static LocalDate Gregorian(int year, int month, int day) => new(year, month, day, CalendarSystem.Gregorian);

    private static LocalDate Hebrew(int year, int month, int day) => new(year, month, day, CalendarSystem.HebrewCivil);
}
