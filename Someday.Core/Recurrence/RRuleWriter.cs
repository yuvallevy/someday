using System.Globalization;
using NodaTime;
using NodaTime.Text;

namespace Someday.Core.Recurrence;

/// <summary>
/// Writes RecurrenceRule objects as RRULE content lines (RFC 5545 §3.3.10 with the RFC 7529 extensions),
/// in the form Google Calendar's "recurrence" field expects.
/// </summary>
public static class RRuleWriter
{
    private static readonly LocalDatePattern DatePattern = LocalDatePattern.CreateWithInvariantCulture("yyyyMMdd");

    private static readonly InstantPattern UtcDateTimePattern =
        InstantPattern.CreateWithInvariantCulture("yyyyMMdd'T'HHmmss'Z'");

    /// <summary>
    /// Writes the rule as "RRULE:...". Parts are written in a fixed order, and parts at their default value
    /// (INTERVAL=1, WKST=MO, SKIP=OMIT) are left out, so equal rules always produce equal strings.
    /// </summary>
    public static string Write(RecurrenceRule rule)
    {
        var parts = new List<string>();
        if (rule.Scale is not null) parts.Add($"RSCALE={RScale.NameOf(rule.Scale)}");
        parts.Add($"FREQ={rule.Frequency.ToString().ToUpperInvariant()}");
        if (rule.Count is { } count) parts.Add($"COUNT={Format(count)}");
        if (rule.Until is { } until) parts.Add($"UNTIL={FormatUntil(until)}");
        if (rule.Interval != 1) parts.Add($"INTERVAL={Format(rule.Interval)}");
        if (rule.ByMonth.Count > 0) parts.Add($"BYMONTH={string.Join(',', rule.ByMonth)}");
        if (rule.ByMonthDay.Count > 0) parts.Add($"BYMONTHDAY={string.Join(',', rule.ByMonthDay.Select(Format))}");
        if (rule.ByDay.Count > 0) parts.Add($"BYDAY={string.Join(',', rule.ByDay.Select(FormatWeekdayNum))}");
        if (rule.BySetPos.Count > 0) parts.Add($"BYSETPOS={string.Join(',', rule.BySetPos.Select(Format))}");
        if (rule.WeekStart != IsoDayOfWeek.Monday) parts.Add($"WKST={FormatWeekday(rule.WeekStart)}");
        if (rule.Skip != SkipMode.Omit) parts.Add($"SKIP={rule.Skip.ToString().ToUpperInvariant()}");
        if (rule.DayOffset != 0) parts.Add($"{RRuleParser.DayOffsetPart}={Format(rule.DayOffset)}");
        return "RRULE:" + string.Join(';', parts);
    }

    private static string FormatUntil(RecurrenceUntil until) => until switch
    {
        RecurrenceUntil.Date date => DatePattern.Format(date.Value.WithCalendar(CalendarSystem.Iso)),
        RecurrenceUntil.Moment moment => UtcDateTimePattern.Format(moment.Value),
        _ => throw new ArgumentOutOfRangeException(nameof(until))
    };

    private static string FormatWeekdayNum(WeekdayNum weekday) =>
        (weekday.Ordinal is { } ordinal ? Format(ordinal) : "") + FormatWeekday(weekday.Day);

    private static string FormatWeekday(IsoDayOfWeek day) => day switch
    {
        IsoDayOfWeek.Monday => "MO",
        IsoDayOfWeek.Tuesday => "TU",
        IsoDayOfWeek.Wednesday => "WE",
        IsoDayOfWeek.Thursday => "TH",
        IsoDayOfWeek.Friday => "FR",
        IsoDayOfWeek.Saturday => "SA",
        IsoDayOfWeek.Sunday => "SU",
        _ => throw new ArgumentOutOfRangeException(nameof(day))
    };

    private static string Format(int value) => value.ToString(CultureInfo.InvariantCulture);
}
