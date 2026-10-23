using NodaTime;

namespace Someday.Core.Recurrence;

/// <summary>
/// Maps between NodaTime calendar systems and the RFC 7529 (RSCALE) calendar names and month numbering.
/// </summary>
public static class RScale
{
    /// <summary>
    /// Maps ISO to Gregorian (they only differ in NodaTime's internals), so equal rules have equal scales.
    /// Throws if the calendar is not supported.
    /// </summary>
    public static CalendarSystem Normalize(CalendarSystem calendar) =>
        calendar == CalendarSystem.Iso ? CalendarSystem.Gregorian : calendar;

    /// <summary>
    /// Returns the RSCALE month that the given date falls in.
    /// </summary>
    public static RScaleMonth MonthOf(LocalDate date)
    {
        var calendar = Normalize(date.Calendar);
        if (calendar != CalendarSystem.HebrewCivil) return new RScaleMonth(date.Month);

        // Civil numbering starts at Tishri. In a leap year, month 6 is Adar I (5L) and everything after it is shifted
        // up by one compared to RSCALE numbering, which always calls Adar / Adar II month 6.
        if (calendar.GetMonthsInYear(date.Year) == 12 || date.Month < 6) return new RScaleMonth(date.Month);
        return date.Month == 6 ? new RScaleMonth(5, IsLeap: true) : new RScaleMonth(date.Month - 1);
    }

    /// <summary>
    /// Returns the NodaTime month number of the given RSCALE month in the given year,
    /// or null if the month does not occur in that year (for example, Adar I in a common Hebrew year).
    /// </summary>
    public static int? MonthIndex(CalendarSystem scale, int year, RScaleMonth month)
    {
        var monthsInYear = scale.GetMonthsInYear(year);
        if (scale != CalendarSystem.HebrewCivil)
            return !month.IsLeap && month.Number <= monthsInYear ? month.Number : null;

        var isLeapYear = monthsInYear == 13;
        if (month.IsLeap) return isLeapYear && month.Number == 5 ? 6 : null;
        if (month.Number > 12) return null;
        return isLeapYear && month.Number >= 6 ? month.Number + 1 : month.Number;
    }

    /// <summary>
    /// Returns true if the given month can occur at all in the given calendar.
    /// </summary>
    public static bool IsValidMonth(CalendarSystem scale, RScaleMonth month)
    {
        scale = Normalize(scale);
        // RSCALE month numbers (unlike NodaTime month numbers) never go past 12
        if (month.Number is < 1 or > 12) return false;
        // Where NodaTime handles 13-month years by going up to 13, RFC 7529 instead adds an extra fifth month
        return !month.IsLeap || scale == CalendarSystem.HebrewCivil && month.Number == 5;
    }
}
