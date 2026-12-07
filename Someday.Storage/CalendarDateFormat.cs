using System.Globalization;
using NodaTime;
using NodaTime.TimeZones;
using NodaTime.Text;
using Someday.Core.Recurrence;

namespace Someday.Storage;

/// <summary>
/// Writes and reads dates, date-times, calendar systems, and offsets as stored in the database.
/// </summary>
/// <remarks>
/// <para>
/// Dates are stored in their own calendar system, never converted to another one, so a stored date keeps naming the
/// date the user meant even if a calendar's rules are revised (Umm al-Qura, for example, is a published table).
/// </para>
/// <para>
/// The calendar system is stored by its RSCALE name (a CLDR calendar identifier, uppercased), e.g. HEBREW.
/// Dates are written as year-month-day, with the month in RFC 7529 RSCALE numbering: a leap month gets an "L",
/// so 14 Adar I 5787 is "5787-05L-14". Unlike NodaTime's month numbers, these don't shift in leap years and don't
/// depend on NodaTime's civil or scriptural numbering of Hebrew months. Years are padded to four digits, so text order
/// conveniently aligns with date order within one calendar system ("05" sorts before "05L", which sorts before "06").
/// </para>
/// </remarks>
internal static class CalendarDateFormat
{
    private const string Gregorian = "GREGORIAN";

    private static readonly LocalTimePattern TimePattern =
        LocalTimePattern.CreateWithInvariantCulture("HH':'mm':'ss.FFFFFFFFF");

    // "+02", "+05:30", "-03:00:30": trailing zero components are left out.
    private static readonly OffsetPattern OffsetPattern = OffsetPattern.GeneralInvariant;

    /// <summary>
    /// Returns the name a calendar system is stored under.
    /// Throws NotSupportedException for a calendar system whose name would read back as a different system.
    /// </summary>
    /// <remarks>
    /// RScale maps all three of NodaTime's Persian calendars to PERSIAN, which reads back as the astronomical one;
    /// a date stored from the others could then name a different day.
    /// The Gregorian calendar system and CalendarSystem.Iso name every day identically, so either is accepted.
    /// </remarks>
    public static string NameOf(CalendarSystem calendar)
    {
        var name = RScale.NameOf(calendar);
        if (name != Gregorian && RScale.CalendarOf(name) != calendar)
            throw new NotSupportedException($"Calendar system '{calendar.Id}' can't be stored: '{name}' reads back as '{RScale.CalendarOf(name).Id}'.");
        return name;
    }

    /// <summary>
    /// Returns the calendar system stored under the given name.
    /// GREGORIAN reads back as CalendarSystem.Iso, the Gregorian calendar system that NodaTime and the provider
    /// mappers use by default, since NodaTime treats dates in CalendarSystem.Iso and CalendarSystem.Gregorian as unequal.
    /// </summary>
    public static CalendarSystem CalendarOf(string name) =>
        name == Gregorian ? CalendarSystem.Iso : RScale.CalendarOf(name);

    /// <summary>
    /// Writes a date in its own calendar system, e.g. "5787-05L-14".
    /// </summary>
    public static string FormatDate(LocalDate date)
    {
        NameOf(date.Calendar); // Validates that the calendar system can be stored.
        if (date.Year < 1) throw new NotSupportedException($"Year {date.Year} can't be stored.");
        var month = RScale.MonthOf(date);
        return string.Create(CultureInfo.InvariantCulture, $"{date.Year:D4}-{month.Number:D2}{(month.IsLeap ? "L" : "")}-{date.Day:D2}");
    }

    /// <summary>
    /// Reads a date written by FormatDate, in the given calendar system.
    /// </summary>
    public static LocalDate ParseDate(string text, CalendarSystem calendar)
    {
        var parts = text.Split('-');
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ||
            !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day))
            throw new FormatException($"Malformed date '{text}'.");

        var month = RScaleMonth.Parse(parts[1]);
        var monthIndex = RScale.MonthIndex(calendar, year, month)
            ?? throw new FormatException($"Month {month} does not occur in year {year} of '{calendar.Id}'.");
        if (day < 1 || day > calendar.GetDaysInMonth(year, monthIndex))
            throw new FormatException($"Day {day} does not occur in month {month} of year {year} of '{calendar.Id}'.");
        return new LocalDate(year, monthIndex, day, calendar);
    }

    /// <summary>
    /// Writes a wall-clock date-time in its own calendar system, e.g. "5787-05L-14T19:00:00".
    /// </summary>
    public static string FormatDateTime(LocalDateTime dateTime) =>
        FormatDate(dateTime.Date) + "T" + TimePattern.Format(dateTime.TimeOfDay);

    /// <summary>
    /// Reads a date-time written by FormatDateTime, in the given calendar system.
    /// </summary>
    public static LocalDateTime ParseDateTime(string text, CalendarSystem calendar)
    {
        var separator = text.IndexOf('T');
        if (separator < 0) throw new FormatException($"Malformed date-time '{text}'.");
        return ParseDate(text[..separator], calendar) + TimePattern.Parse(text[(separator + 1)..]).GetValueOrThrow();
    }

    public static string FormatOffset(Offset offset) => OffsetPattern.Format(offset);

    public static Offset ParseOffset(string text) => OffsetPattern.Parse(text).GetValueOrThrow();

    /// <summary>
    /// Places a stored wall-clock time back in its time zone, using the offset it had when stored to choose between
    /// the two candidates in a repeated hour (when clocks go back). A time in a skipped hour (when clocks go forward,
    /// possible if the zone's rules changed since it was stored) is moved forward by the length of the gap.
    /// </summary>
    public static ZonedDateTime ToZoned(LocalDateTime dateTime, DateTimeZone zone, Offset storedOffset) =>
        dateTime.InZone(zone, Resolvers.CreateMappingResolver(
            (earlier, later) => later.Offset == storedOffset ? later : earlier,
            Resolvers.ReturnForwardShifted));

    public static DateTimeZone ZoneOf(string id) =>
        DateTimeZoneProviders.Tzdb.GetZoneOrNull(id)
        ?? (id == DateTimeZone.Utc.Id ? DateTimeZone.Utc : throw new FormatException($"Unknown time zone '{id}'."));
}
