using System.Globalization;
using NodaTime;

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

        if (calendarSystem == CalendarSystem.Gregorian)
            return CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(monthNumber);
        if (calendarSystem == CalendarSystem.HebrewCivil)
            return CalendarSystem.HebrewCivil.IsLeapYear(year)
                ? HebrewLeapMonthsEnglish[monthNumber - 1]
                : HebrewStandardMonthsEnglish[monthNumber - 1];
        if (calendarSystem == CalendarSystem.IslamicBcl)
            return IslamicLunarMonthsEnglish[monthNumber - 1];
        if (calendarSystem == CalendarSystem.PersianAstronomical)
            return PersianMonthsEnglish[monthNumber - 1];
        throw new ArgumentException($"Unsupported calendar system: {calendarSystem}");
    }
}
