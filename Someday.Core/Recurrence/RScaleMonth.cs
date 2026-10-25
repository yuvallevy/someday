using System.Globalization;

namespace Someday.Core.Recurrence;

/// <summary>
/// A month as identified by RFC 7529 (RSCALE): a regular month number, optionally marked as the leap month that
/// follows it. For example, in the Hebrew calendar Adar I is "5L" (the leap month after Shevat = 5), and
/// Adar / Adar II is "6".
/// </summary>
/// <remarks>
/// Unlike NodaTime month numbers, RSCALE month numbers are stable across years: Nisan is always 7, whether or not
/// the year has a leap month. Use RScale to convert between the two.
/// </remarks>
public readonly record struct RScaleMonth(int Number, bool IsLeap = false)
{
    public override string ToString() =>
        Number.ToString(CultureInfo.InvariantCulture) + (IsLeap ? "L" : "");

    public static RScaleMonth Parse(string text)
    {
        var isLeap = text.EndsWith('L') || text.EndsWith('l');
        var numberText = isLeap ? text[..^1] : text;
        if (!int.TryParse(numberText, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1)
            throw new FormatException($"Invalid RSCALE month '{text}'.");
        return new RScaleMonth(number, isLeap);
    }
}
