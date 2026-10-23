using NodaTime;

namespace Someday.Core.Recurrence;

public enum Frequency { Daily, Weekly, Monthly, Yearly }

/// <summary>
/// What to do with an occurrence that falls on a date that doesn't exist (RFC 7529 SKIP), such as February 30,
/// 30 Heshvan in a year where Heshvan has 29 days, or Adar I in a common Hebrew year.
/// </summary>
public enum SkipMode { Omit, Backward, Forward }

/// <summary>
/// An entry in BYDAY: a weekday, optionally with an ordinal (e.g. "2TU" = second Tuesday, "-1FR" = last Friday).
/// </summary>
public readonly record struct WeekdayNum(IsoDayOfWeek Day, int? Ordinal = null);

/// <summary>
/// The end of a recurrence given by UNTIL, inclusive.
/// UNTIL values are always Gregorian, even when the rule uses another RSCALE.
/// </summary>
public abstract record RecurrenceUntil
{
    public sealed record Date(LocalDate Value) : RecurrenceUntil;

    public sealed record Moment(Instant Value) : RecurrenceUntil;
}

/// <summary>
/// A single RRULE (RFC 5545 §3.3.10), with the RFC 7529 extensions for non-Gregorian calendars (RSCALE, leap months,
/// SKIP).
/// </summary>
/// <remarks>
/// Only the parts that make sense for a calendar app are supported: sub-daily frequencies, BYWEEKNO, BYYEARDAY,
/// BYHOUR, BYMINUTE, and BYSECOND are rejected by the parser.
/// </remarks>
public sealed record RecurrenceRule
{
    public required Frequency Frequency { get; init; }
    public int Interval { get; init; } = 1;

    /// <summary>The total number of occurrences, including the first one. Mutually exclusive with Until.</summary>
    public int? Count { get; init; }

    public RecurrenceUntil? Until { get; init; }
    public IReadOnlyList<RScaleMonth> ByMonth { get; init; } = [];
    public IReadOnlyList<int> ByMonthDay { get; init; } = [];
    public IReadOnlyList<WeekdayNum> ByDay { get; init; } = [];
    public IReadOnlyList<int> BySetPos { get; init; } = [];
    public IsoDayOfWeek WeekStart { get; init; } = IsoDayOfWeek.Monday;

    /// <summary>
    /// The calendar the rule is evaluated in, or null for a plain RFC 5545 rule (which is evaluated in the
    /// Gregorian calendar and written without RSCALE).
    /// </summary>
    public CalendarSystem? Scale { get; init; }

    /// <summary>Only allowed when Scale is set (RFC 7529 forbids SKIP without RSCALE).</summary>
    public SkipMode Skip { get; init; } = SkipMode.Omit;

    /// <summary>
    /// The Islamic day adjustment the rule is evaluated with (see CalendarVariant.DayOffset), so that "every 1 Ramadan"
    /// follows the user's reckoning rather than the calculated calendar. Only allowed with an Islamic Scale.
    /// </summary>
    public int DayOffset { get; init; }

    // Records compare collections by reference. Rules need structural comparison the whole way down
    public bool Equals(RecurrenceRule? other) =>
        other is not null &&
        Frequency == other.Frequency &&
        Interval == other.Interval &&
        Count == other.Count &&
        Equals(Until, other.Until) &&
        ByMonth.SequenceEqual(other.ByMonth) &&
        ByMonthDay.SequenceEqual(other.ByMonthDay) &&
        ByDay.SequenceEqual(other.ByDay) &&
        BySetPos.SequenceEqual(other.BySetPos) &&
        WeekStart == other.WeekStart &&
        Scale == other.Scale &&
        Skip == other.Skip &&
        DayOffset == other.DayOffset;

    public override int GetHashCode() => HashCode.Combine(Frequency, Interval, Count, Until, Scale, Skip, DayOffset);
}
