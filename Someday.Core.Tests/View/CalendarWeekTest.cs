using NodaTime;
using NodaTime.Text;
using Someday.Core.View;

namespace Someday.Core.Tests.View;

public class CalendarWeekTest
{
    [Theory]
    [InlineData("2026-10-16", IsoDayOfWeek.Sunday, "2026-10-11")] // Friday
    [InlineData("2026-10-11", IsoDayOfWeek.Sunday, "2026-10-11")] // First day itself
    [InlineData("2026-10-17", IsoDayOfWeek.Sunday, "2026-10-11")] // Last day of the week
    [InlineData("2026-10-16", IsoDayOfWeek.Monday, "2026-10-12")]
    [InlineData("2026-10-11", IsoDayOfWeek.Monday, "2026-10-05")] // Sunday belongs to the previous Monday's week
    [InlineData("2026-10-01", IsoDayOfWeek.Sunday, "2026-09-27")] // Crosses a month boundary
    public void StartOf_ReturnsFirstDayOfContainingWeek(string date, IsoDayOfWeek firstDayOfWeek, string expected)
    {
        var actual = CalendarWeek.StartOf(Parse(date), firstDayOfWeek);

        Assert.Equal(Parse(expected), actual);
    }

    private static LocalDate Parse(string date) => LocalDatePattern.Iso.Parse(date).Value;
}
