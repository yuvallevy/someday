using NodaTime;
using Someday.Core.Recurrence;

namespace Someday.Core.Tests.Recurrence;

public class RScaleTest
{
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
