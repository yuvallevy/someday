using NodaTime;
using NodaTime.Calendars;

namespace Someday.Core;

/// <summary>
/// A calendar as the user reckons it: a calendar system, plus (for Islamic calendars) a day adjustment.
/// </summary>
/// <remarks>
/// <para>
/// Islamic months traditionally begin with the sighting of the new crescent moon, which can't be calculated in
/// advance and varies by country and community. Umm al-Qura and the tabular calendars are calculated approximations,
/// so users following local sighting may be a day or two off from them. DayOffset shifts every date to compensate,
/// like the Hijri adjustment in Windows and Outlook: with an offset of -1, the day Umm al-Qura calls 1 Ramadan is
/// shown as 29 or 30 Sha'ban, and 1 Ramadan is the day after.
/// </para>
/// <para>
/// A fixed offset is only an approximation too, since the real difference can change from month to month.
/// </para>
/// </remarks>
public sealed record CalendarVariant
{
    private const int MaxDayOffset = 2;

    public static readonly CalendarVariant Gregorian = new(CalendarSystem.Gregorian);
    public static readonly CalendarVariant Hebrew = new(CalendarSystem.HebrewCivil);
    public static readonly CalendarVariant Persian = new(CalendarSystem.PersianAstronomical);

    /// <summary>
    /// Umm al-Qura, the official calendar of Saudi Arabia.
    /// </summary>
    public static readonly CalendarVariant IslamicUmmAlQura = new(CalendarSystem.UmAlQura);

    /// <summary>
    /// The arithmetic (tabular) Islamic calendar with the civil (Friday) epoch, CLDR's "islamic-civil".
    /// </summary>
    public static readonly CalendarVariant IslamicTabular =
        new(CalendarSystem.GetIslamicCalendar(IslamicLeapYearPattern.Base16, IslamicEpoch.Civil));

    public CalendarVariant(CalendarSystem system, int dayOffset = 0)
    {
        if (dayOffset != 0 && !IsIslamic(system))
            throw new ArgumentException("Only Islamic calendars can have a day offset.", nameof(dayOffset));
        if (Math.Abs(dayOffset) > MaxDayOffset)
            throw new ArgumentOutOfRangeException(nameof(dayOffset), dayOffset, $"Must be between -{MaxDayOffset} and {MaxDayOffset}.");

        System = system;
        DayOffset = dayOffset;
    }

    public CalendarSystem System { get; }

    /// <summary>
    /// The number of days to add to System's date for a day to get the date the user knows it by.
    /// Always 0 for non-Islamic calendars.
    /// </summary>
    public int DayOffset { get; }

    /// <summary>
    /// Returns the date the user knows the given day by, in this calendar.
    /// </summary>
    /// <remarks>
    /// The result is a label, not the same day: with a non-zero offset it is a different day in NodaTime's terms.
    /// Use it only for showing dates (day numbers, month names), never for date arithmetic or comparisons.
    /// </remarks>
    public LocalDate DisplayDate(LocalDate date) => date.WithCalendar(System).PlusDays(DayOffset);

    private static bool IsIslamic(CalendarSystem system) => system.Eras.Contains(Era.AnnoHegirae);
}
