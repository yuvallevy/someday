using NodaTime;
using NodaTime.Text;

namespace Someday.Core.Recurrence;

/// <summary>
/// Writes a RecurrenceSet as iCalendar recurrence lines (RRULE, RDATE, EXDATE).
/// The inverse of RecurrenceLineParser: parsing the lines gives back an equal set.
/// </summary>
/// <remarks>
/// <para>
/// RDATE and EXDATE values are iCalendar DATE values, which are Gregorian by definition.
/// Every date is therefore converted to the Gregorian calendar system before being written as text.
/// This decision diverges from Someday's underlying ideal of storing dates in their own calendar system,
/// prioritizing compatibility with iCalendar recurrence notation instead.
/// Non-Gregorian recurrence is expressed in the rule's RSCALE, which is in line with the iCalendar standard;
/// this covers the vast majority of use cases (only breaking if conversion rules change).
/// </para>
/// <para>
/// Dates are written as DATE values even for timed events, since RecurrenceSet identifies occurrences by date only.
/// That is enough for Someday's own storage and for RecurrenceLineParser, but strict iCalendar clients expect an
/// EXDATE to have the same value type as the event's start, so sending these lines to a provider may need
/// date-times instead.
/// </para>
/// </remarks>
public static class RecurrenceLineWriter
{
    private static readonly LocalDatePattern DatePattern = LocalDatePattern.CreateWithInvariantCulture("yyyyMMdd");

    public static IReadOnlyList<string> Write(RecurrenceSet set)
    {
        var lines = new List<string>();
        if (set.Rule is { } rule) lines.Add(RRuleWriter.Write(rule));
        if (set.ExtraDates.Count > 0) lines.Add("RDATE;VALUE=DATE:" + FormatDates(set.ExtraDates));
        if (set.ExcludedDates.Count > 0) lines.Add("EXDATE;VALUE=DATE:" + FormatDates(set.ExcludedDates));
        return lines;
    }

    private static string FormatDates(IEnumerable<LocalDate> dates) =>
        string.Join(',', dates.Select(date => DatePattern.Format(date.WithCalendar(CalendarSystem.Iso))));
}
