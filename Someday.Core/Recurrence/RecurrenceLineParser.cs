using NodaTime;
using NodaTime.Text;

namespace Someday.Core.Recurrence;

/// <summary>
/// Parses the recurrence lines of an iCalendar event (RRULE, RDATE, and EXDATE, as found in Google Calendar's
/// "recurrence" field) into a RecurrenceSet.
/// </summary>
/// <remarks>
/// Throws FormatException for malformed lines, and NotSupportedException for valid ones RecurrenceSet can't
/// represent: EXRULE, more than one RRULE, RDATE periods, and RDATEs at a different time of day than the event
/// (an occurrence's time comes from the event's start, so those would show at the wrong time).
/// </remarks>
public static class RecurrenceLineParser
{
    private static readonly LocalDatePattern DatePattern = LocalDatePattern.CreateWithInvariantCulture("yyyyMMdd");

    private static readonly LocalDateTimePattern DateTimePattern =
        LocalDateTimePattern.CreateWithInvariantCulture("yyyyMMdd'T'HHmmss");

    public static RecurrenceSet ParseForAllDayEvent(IEnumerable<string> lines) => Parse(lines, start: null);

    public static RecurrenceSet ParseForTimedEvent(IEnumerable<string> lines, ZonedDateTime start) => Parse(lines, start);

    private static RecurrenceSet Parse(IEnumerable<string> lines, ZonedDateTime? start)
    {
        RecurrenceRule? rule = null;
        var extraDates = new List<LocalDate>();
        var excludedDates = new List<LocalDate>();

        foreach (var line in lines)
        {
            var contentLine = ContentLine.Parse(line);
            switch (contentLine.Name)
            {
                case "RRULE":
                    if (rule is not null) throw new NotSupportedException("Events with more than one RRULE are not supported.");
                    rule = RRuleParser.Parse(contentLine.Value);
                    break;

                case "RDATE":
                    if (contentLine.Parameters.GetValueOrDefault("VALUE") == "PERIOD")
                        throw new NotSupportedException("RDATE periods are not supported.");
                    extraDates.AddRange(ParseDates(contentLine, start, requireStartTime: true));
                    break;

                case "EXDATE":
                    excludedDates.AddRange(ParseDates(contentLine, start, requireStartTime: false));
                    break;

                case "EXRULE":
                    throw new NotSupportedException("EXRULE is not supported.");

                default:
                    throw new FormatException($"'{contentLine.Name}' is not a recurrence property.");
            }
        }

        return new RecurrenceSet(rule, extraDates, excludedDates);
    }

    /// <summary>
    /// Parses the comma-separated DATE or DATE-TIME values of an RDATE or EXDATE line into the dates of the
    /// occurrences they refer to.
    /// </summary>
    private static IEnumerable<LocalDate> ParseDates(ContentLine line, ZonedDateTime? start, bool requireStartTime)
    {
        var zone = line.Parameters.TryGetValue("TZID", out var tzid)
            ? DateTimeZoneProviders.Tzdb.GetZoneOrNull(tzid) ?? throw new FormatException($"Unknown time zone '{tzid}'.")
            : null;

        foreach (var value in line.Value.Split(','))
        {
            if (value.Length == 8)
            {
                yield return DatePattern.Parse(value).GetValueOrThrow();
                continue;
            }

            // A date-time is UTC (with Z), in its TZID zone, or floating (taken to be in the event's zone).
            var isUtc = value.EndsWith('Z');
            var localDateTime = DateTimePattern.Parse(isUtc ? value[..^1] : value).GetValueOrThrow();
            var eventZone = start?.Zone ?? DateTimeZone.Utc;
            var instant = isUtc
                ? localDateTime.InUtc().ToInstant()
                : localDateTime.InZoneLeniently(zone ?? eventZone).ToInstant();
            var inEventZone = instant.InZone(eventZone);

            if (requireStartTime && start is { } startTime && inEventZone.TimeOfDay != startTime.TimeOfDay)
                throw new NotSupportedException($"RDATE '{value}' is at a different time of day than the event.");

            yield return inEventZone.Date;
        }
    }

    /// <summary>
    /// An iCalendar content line (RFC 5545 §3.1), e.g. "EXDATE;TZID=America/New_York:20261109T090000".
    /// Names and parameter names are uppercased; parameter values are unquoted.
    /// </summary>
    private sealed record ContentLine(string Name, IReadOnlyDictionary<string, string> Parameters, string Value)
    {
        public static ContentLine Parse(string line)
        {
            var valueStart = FindValueSeparator(line);
            if (valueStart < 0) throw new FormatException($"Malformed recurrence line '{line}'.");

            var nameAndParameters = line[..valueStart].Split(';');
            var parameters = new Dictionary<string, string>();
            foreach (var parameter in nameAndParameters.Skip(1))
            {
                var separator = parameter.IndexOf('=');
                if (separator <= 0) throw new FormatException($"Malformed parameter '{parameter}' in '{line}'.");
                parameters[parameter[..separator].ToUpperInvariant()] = parameter[(separator + 1)..].Trim('"');
            }

            return new ContentLine(nameAndParameters[0].ToUpperInvariant(), parameters, line[(valueStart + 1)..]);
        }

        /// <summary>
        /// Returns the index of the colon separating the name and parameters from the value,
        /// skipping colons inside quoted parameter values.
        /// </summary>
        private static int FindValueSeparator(string line)
        {
            var inQuotes = false;
            for (var i = 0; i < line.Length; i++)
            {
                if (line[i] == '"') inQuotes = !inQuotes;
                else if (line[i] == ':' && !inQuotes) return i;
            }
            return -1;
        }
    }
}
