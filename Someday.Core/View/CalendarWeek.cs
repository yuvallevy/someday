using NodaTime;

namespace Someday.Core.View;

public static class CalendarWeek
{
    /// <summary>
    /// Returns the first day of the week containing the given date, where weeks begin on the given day.
    /// Works for any calendar system, since every calendar supported by NodaTime uses the same 7-day week.
    /// </summary>
    public static LocalDate StartOf(LocalDate date, IsoDayOfWeek firstDayOfWeek) =>
        date.With(DateAdjusters.PreviousOrSame(firstDayOfWeek));

    /// <summary>
    /// Returns the last day of the week containing the given date, where weeks begin on the given day.
    /// Works for any calendar system, since every calendar supported by NodaTime uses the same 7-day week.
    /// </summary>
    public static LocalDate EndOf(LocalDate date, IsoDayOfWeek firstDayOfWeek) =>
        date.With(DateAdjusters.Next(firstDayOfWeek)).PlusDays(-1);
}
