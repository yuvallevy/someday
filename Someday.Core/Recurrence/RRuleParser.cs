using System.Globalization;
using NodaTime;
using NodaTime.Text;

namespace Someday.Core.Recurrence;

/// <summary>
/// Parses RRULE values (RFC 5545 §3.3.10 with the RFC 7529 extensions) into RecurrenceRule objects.
/// </summary>
/// <remarks>
/// Throws FormatException for malformed rules, and NotSupportedException for valid rules that use features
/// RecurrenceRule currently doesn't model (e.g. FREQ=HOURLY or BYWEEKNO).
/// </remarks>
public static class RRuleParser
{
    private const string Prefix = "RRULE:";

    /// <summary>
    /// Someday's own rule part for RecurrenceRule.DayOffset. Not part of any RFC.
    /// </summary>
    internal const string DayOffsetPart = "X-SOMEDAY-DAYOFFSET";

    private static readonly LocalDatePattern DatePattern = LocalDatePattern.CreateWithInvariantCulture("yyyyMMdd");

    private static readonly InstantPattern UtcDateTimePattern =
        InstantPattern.CreateWithInvariantCulture("yyyyMMdd'T'HHmmss'Z'");

    /// <summary>
    /// These parts of RRULE are currently out of scope for this app.
    /// </summary>
    private static readonly HashSet<string> UnsupportedParts =
        ["BYWEEKNO", "BYYEARDAY", "BYHOUR", "BYMINUTE", "BYSECOND"];

    /// <summary>
    /// Parses a rule, with or without the leading RRULE: prefix.
    /// </summary>
    public static RecurrenceRule Parse(string text)
    {
        // Remove the RRULE: prefix if present
        if (text.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) text = text[Prefix.Length..];

        var parts = ParseRRuleParts(text);
        ValidateRRuleParts(parts);
        return RRulePartsToRecurrenceRule(parts);
    }

    /// <summary>
    /// Parses an RRULE string value into a dictionary of part names to values.
    /// </summary>
    private static Dictionary<string, string> ParseRRuleParts(string text)
    {
        var parts = new Dictionary<string, string>();
        foreach (var part in text.Split(';'))
        {
            var separator = part.IndexOf('=');
            if (separator <= 0) throw new FormatException($"Malformed RRULE part '{part}'.");
            var name = part[..separator].ToUpperInvariant();
            if (!parts.TryAdd(name, part[(separator + 1)..]))
                throw new FormatException($"RRULE part '{name}' appears more than once.");
        }

        return parts;
    }

    /// <summary>
    /// Throws NotSupportedException if any RRULE part in the given dictionary is not supported.
    /// </summary>
    private static void ValidateRRuleParts(Dictionary<string, string> parts)
    {
        foreach (var name in parts.Keys)
            if (UnsupportedParts.Contains(name))
                throw new NotSupportedException($"RRULE part '{name}' is not currently supported.");
    }

    /// <summary>
    /// Converts the parsed RRULE parts into a RecurrenceRule.
    /// Throws FormatException if the rule is missing a FREQ part.
    /// </summary>
    private static RecurrenceRule RRulePartsToRecurrenceRule(Dictionary<string, string> parts)
    {
        parts.Remove("FREQ", out var frequencyString);
        var rule = new RecurrenceRule
            { Frequency = ParseFrequency(frequencyString ?? throw new FormatException("RRULE requires a FREQ part.")) };
        foreach (var (name, value) in parts)
        {
            rule = name switch
            {
                "INTERVAL" => rule with { Interval = ParseInt(value) },
                "COUNT" => rule with { Count = ParseInt(value) },
                "UNTIL" => rule with { Until = ParseUntil(value) },
                "BYMONTH" => rule with { ByMonth = ParseList(value, RScaleMonth.Parse) },
                "BYMONTHDAY" => rule with { ByMonthDay = ParseList(value, ParseInt) },
                "BYDAY" => rule with { ByDay = ParseList(value, ParseWeekdayNum) },
                "BYSETPOS" => rule with { BySetPos = ParseList(value, ParseInt) },
                "WKST" => rule with { WeekStart = ParseWeekday(value) },
                "RSCALE" => rule with { Scale = RScale.CalendarOf(value) },
                "SKIP" => rule with { Skip = ParseSkip(value) },
                DayOffsetPart => rule with { DayOffset = ParseInt(value) },
                _ => throw new NotSupportedException($"RRULE part '{name}' is not supported.")
            };
        }

        rule.Validate();
        return rule;
    }

    /// <summary>
    /// Parses a frequency string into a Frequency enum value if supported.
    /// Throws NotSupportedException for valid but unsupported frequencies, and FormatException for unknown frequencies.
    /// </summary>
    private static Frequency ParseFrequency(string text) => text.ToUpperInvariant() switch
    {
        "DAILY" => Frequency.Daily,
        "WEEKLY" => Frequency.Weekly,
        "MONTHLY" => Frequency.Monthly,
        "YEARLY" => Frequency.Yearly,
        "SECONDLY" or "MINUTELY" or "HOURLY" => throw new NotSupportedException($"FREQ={text} is not supported."),
        _ => throw new FormatException($"Unknown FREQ '{text}'.")
    };

    private static SkipMode ParseSkip(string text) => text.ToUpperInvariant() switch
    {
        "OMIT" => SkipMode.Omit,
        "BACKWARD" => SkipMode.Backward,
        "FORWARD" => SkipMode.Forward,
        _ => throw new FormatException($"Unknown SKIP '{text}'.")
    };

    private static RecurrenceUntil ParseUntil(string text)
    {
        if (text.Length == 8) return new RecurrenceUntil.Date(DatePattern.Parse(text).GetValueOrThrow());
        if (text.EndsWith('Z')) return new RecurrenceUntil.Moment(UtcDateTimePattern.Parse(text).GetValueOrThrow());
        // RFC 5545 only allows a floating UNTIL when DTSTART is floating, which our events never are.
        throw new NotSupportedException($"UNTIL '{text}' must be a date or a UTC date-time.");
    }

    private static WeekdayNum ParseWeekdayNum(string text)
    {
        if (text.Length < 2) throw new FormatException($"Malformed BYDAY value '{text}'.");
        var day = ParseWeekday(text[^2..]);
        var ordinalText = text[..^2];
        return ordinalText.Length == 0 ? new WeekdayNum(day) : new WeekdayNum(day, ParseInt(ordinalText));
    }

    private static IsoDayOfWeek ParseWeekday(string text) => text.ToUpperInvariant() switch
    {
        "MO" => IsoDayOfWeek.Monday,
        "TU" => IsoDayOfWeek.Tuesday,
        "WE" => IsoDayOfWeek.Wednesday,
        "TH" => IsoDayOfWeek.Thursday,
        "FR" => IsoDayOfWeek.Friday,
        "SA" => IsoDayOfWeek.Saturday,
        "SU" => IsoDayOfWeek.Sunday,
        _ => throw new FormatException($"Unknown weekday '{text}'.")
    };

    private static int ParseInt(string text) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new FormatException($"Invalid number '{text}'.");

    private static IReadOnlyList<T> ParseList<T>(string text, Func<string, T> parseItem) =>
        text.Split(',').Select(parseItem).ToList();
}
