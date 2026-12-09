using NodaTime;
using Someday.Core.View;

namespace Someday.Core.Tests.View;

public class CalendarMonthTest
{
    [Fact]
    public void MonthName_AllIslamicCalendars()
    {
        Assert.Equal("Ramadan", CalendarMonth.MonthName(new LocalDate(1448, 9, 1, CalendarSystem.UmAlQura)));
        Assert.Equal("Ramadan", CalendarMonth.MonthName(new LocalDate(1448, 9, 1, CalendarVariant.IslamicTabular.System)));
        Assert.Equal("Ramadan", CalendarMonth.MonthName(new LocalDate(1448, 9, 1, CalendarSystem.IslamicBcl)));
    }
}
