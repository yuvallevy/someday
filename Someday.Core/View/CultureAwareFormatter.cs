using NodaTime;

namespace Someday.Core.View;

public static class CultureAwareFormatter
{
    /// <summary>
    /// Generates a culture-aware string representation of a year/month range in the range's calendar,
    /// en-dash separated, e.g. "October 2026", "October – November 2026" or "December 2026 – January 2027".
    /// </summary>
    public static string FormatYearMonthRange(LocalDate start, LocalDate end)
    {
        // Common case: displayed range falls within one month
        if (start.Month == end.Month && start.Year == end.Year)
            return $"{CalendarMonth.MonthName(start)} {start.Year}";

        return start.Year == end.Year
            ? $"{CalendarMonth.MonthName(start)} \u2013 {CalendarMonth.MonthName(end)} {start.Year}"
            : $"{CalendarMonth.MonthName(start)} {start.Year} \u2013 {CalendarMonth.MonthName(end)} {end.Year}";
    }
}
