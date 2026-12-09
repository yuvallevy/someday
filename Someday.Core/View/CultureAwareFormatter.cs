using NodaTime;
using NodaTime.Utility;
using System.Globalization;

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

    /// <summary>
    /// Generates a culture-aware short time string representation of a given time to show in the time column.
    /// The format follows the current culture's settings, omitting minutes where AM/PM is present to save screen space.
    /// </summary>
    public static string FormatShortTime(LocalTime time) => FormatShortTime(time, false);

    private static string FormatShortTime(LocalTime time, bool omitAmPm) =>
        Uses24Hour
            ? time.ToString("t", CultureInfo.CurrentCulture)
            : FormatShort12HourTime(time, omitAmPm);

    private static string FormatShort12HourTime(LocalTime time, bool omitAmPm)
    {
        var pattern = (time.Minute == 0, omitAmPm) switch
        {
            (true, true) => "%h",
            (true, false) => "h tt",
            (false, true) => "h:mm",
            (false, false) => "h:mm tt"
        };
        return time.ToString(pattern, CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Generates a culture-aware string representation of the given time range, en-dash separated.
    /// </summary>
    public static string FormatTimeRange(LocalTime start, LocalTime end) =>
        Uses24Hour ? Format24HourTimeRange(start, end) : Format12HourTimeRange(start, end);

    /// <summary>
    /// Generates a 24-hour string representation of the given time range, en-dash separated.
    /// This format always shows hours and minutes.
    /// e.g. "08:00 – 17:00", "14:30 – 18:00", "09:15 – 10:45"
    /// </summary>
    private static string Format24HourTimeRange(LocalTime start, LocalTime end) =>
        $"{FormatShortTime(start, omitAmPm: false)} \u2013 {FormatShortTime(end, omitAmPm: false)}";

    /// <summary>
    /// Generates a 12-hour string representation of the given time range, en-dash separated.
    /// If the start and end times are in the same 12-hour period, the start time omits the AM/PM designator.
    /// e.g. "8 AM – 5 PM", "2:30 – 6 PM", "9:15 – 10:45 AM" (case may change depending on culture)
    /// </summary>
    private static string Format12HourTimeRange(LocalTime start, LocalTime end)
    {
        var inSameHalfDay = start.Hour / 12 == end.Hour / 12;
        return $"{FormatShortTime(start, omitAmPm: inSameHalfDay)} \u2013 {FormatShortTime(end, omitAmPm: false)}";
    }

    /// <summary>
    /// Returns the abbreviated weekday name for the given date, e.g. "Sun".
    /// </summary>
    public static string FormatShortWeekday(LocalDate date) =>
        CultureInfo.CurrentCulture.DateTimeFormat
            .GetAbbreviatedDayName(BclConversions.ToDayOfWeek(date.DayOfWeek));

    private static bool Uses24Hour => CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('H');
}
