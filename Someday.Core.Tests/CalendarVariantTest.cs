using System;
using NodaTime;

namespace Someday.Core.Tests;

public class CalendarVariantTest
{
    [Fact]
    public void DisplayDate_WithoutOffset_ConvertsCalendar()
    {
        Assert.Equal(new LocalDate(5787, 1, 4, CalendarSystem.HebrewCivil),
            CalendarVariant.Hebrew.DisplayDate(new LocalDate(2026, 9, 15)));
    }

    [Fact]
    public void DisplayDate_WithOffset_ShiftsTheLabel()
    {
        var day = new LocalDate(1448, 9, 1, CalendarSystem.UmAlQura).WithCalendar(CalendarSystem.Gregorian);

        Assert.Equal(new LocalDate(1448, 9, 2, CalendarSystem.UmAlQura),
            new CalendarVariant(CalendarSystem.UmAlQura, dayOffset: 1).DisplayDate(day));
    }

    [Fact]
    public void Constructor_RejectsOffsetOutsideIslamicCalendars()
    {
        Assert.Throws<ArgumentException>(() => new CalendarVariant(CalendarSystem.HebrewCivil, dayOffset: 1));
    }

    [Fact]
    public void Constructor_RejectsLargeOffsets()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CalendarVariant(CalendarSystem.UmAlQura, dayOffset: 3));
    }

    [Fact]
    public void Equality_IncludesOffset()
    {
        Assert.Equal(CalendarVariant.IslamicUmmAlQura, new CalendarVariant(CalendarSystem.UmAlQura));
        Assert.NotEqual(CalendarVariant.IslamicUmmAlQura, new CalendarVariant(CalendarSystem.UmAlQura, dayOffset: -1));
    }

    [Fact]
    public void IsIslamic()
    {
        Assert.True(CalendarVariant.IsIslamic(CalendarSystem.UmAlQura));
        Assert.True(CalendarVariant.IsIslamic(CalendarSystem.IslamicBcl));
        Assert.False(CalendarVariant.IsIslamic(CalendarSystem.HebrewCivil));
        Assert.False(CalendarVariant.IsIslamic(CalendarSystem.Julian));
    }
}
