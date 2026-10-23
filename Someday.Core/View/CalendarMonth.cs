using System.Globalization;
using NodaTime;
using NodaTime.Calendars;

namespace Someday.Core.View;

public static class CalendarMonth
{
    private static readonly string[] HebrewStandardMonthsEnglish =
    [
        "Tishri", "Heshvan", "Kislev", "Tevet", "Shevat", "Adar", "Nisan", "Iyar", "Sivan", "Tammuz", "Av", "Elul"
    ];

    private static readonly string[] HebrewLeapMonthsEnglish =
    [
        "Tishri", "Heshvan", "Kislev", "Tevet", "Shevat", "Adar I", "Adar II", "Nisan", "Iyar", "Sivan", "Tammuz", "Av",
        "Elul"
    ];

    private static readonly string[] IslamicLunarMonthsEnglish =
    [
        "Muharram", "Safar", "Rabiʽ al-awwal", "Rabiʽ al-thani", "Jumada al-awwal", "Jumada al-thani", "Rajab",
        "Shaʽban", "Ramadan", "Shawwal", "Dhu al-Qiʽdah", "Dhu al-Hijjah"
    ];

    private static readonly string[] PersianMonthsEnglish =
    [
        "Farvardin", "Ordibehesht", "Khordad", "Tir", "Mordad", "Shahrivar", "Mehr", "Aban", "Azar", "Dey", "Bahman",
        "Esfand"
    ];

    public static string MonthName(LocalDate date)
    {
        var monthNumber = date.Month;
        var year = date.Year;
        var calendarSystem = date.Calendar;

        if (calendarSystem.Eras.Contains(Era.Common))
            return CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(monthNumber);
        if (calendarSystem.Eras.Contains(Era.AnnoMundi))
            return CalendarSystem.HebrewCivil.IsLeapYear(year)
                ? HebrewLeapMonthsEnglish[monthNumber - 1]
                : HebrewStandardMonthsEnglish[monthNumber - 1];
        if (calendarSystem.Eras.Contains(Era.AnnoHegirae))
            return IslamicLunarMonthsEnglish[monthNumber - 1];
        if (calendarSystem.Eras.Contains(Era.AnnoPersico))
            return PersianMonthsEnglish[monthNumber - 1];
        throw new ArgumentException($"Unsupported calendar system: {calendarSystem}");
    }

    /// <summary>
    /// A caption for a displayed date range, in the range's calendar, e.g. "October 2026",
    /// "October – November 2026" or "December 2026 – January 2027".
    /// </summary>
    public static string RangeCaption(LocalDate start, LocalDate end)
    {
        // Common case: displayed range falls within one month
        if (start.Month == end.Month && start.Year == end.Year)
            return $"{MonthName(start)} {start.Year}";

        return start.Year == end.Year
            ? $"{MonthName(start)} \u2013 {MonthName(end)} {start.Year}"
            : $"{MonthName(start)} {start.Year} \u2013 {MonthName(end)} {end.Year}";
    }
}
