namespace Someday.Core.Recurrence;

/// <summary>
/// A month as identified by RFC 7529 (RSCALE): a regular month number, optionally marked as the leap month that
/// follows it.
/// </summary>
/// <remarks>
/// Unlike NodaTime month numbers, RSCALE month numbers are stable across years: Nisan is always 7, whether or not
/// the year has a leap month. Use RScale to convert between the two.
/// </remarks>
public readonly record struct RScaleMonth(int Number, bool IsLeap = false);
