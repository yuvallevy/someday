using Eto.Drawing;
using NodaTime;

namespace Someday.Desktop;

internal static class DaySpanViewHelpers
{
    // Base width - arbitrary number, will be scaled to fit the available space by TableLayout
    public const int DayColumnBaseWidth = 48;

    // Width of the hour label column on the left
    public const int TimeColumnWidth = 64;

    // One hour will take up this much vertical space in the day span view
    private const int DaySpanItemHourHeight = 60;

    private const int MinutesInHour = 60;

    // For the visual representation of the day, we're always going to assume 24 hours per day, ignoring potential DST
    // shenaniganry. In a week view there's only ever going to be one non-24-hour day, so this is a reasonable sacrifice
    // to make if we want to keep the table layout perfectly rectangular.
    // TODO: Taking DST into account might actually be useful for single-day view. Consider revising.
    public const int HoursInDay = 24;

    public const int DayColumnHeight = DaySpanItemHourHeight * HoursInDay;

    // Vertical space taken by each all-day event card, including the card's margins
    public const int AllDayCardSlotHeight = 28;

    // Color of the separators between days and between hours
    public static readonly Color GridlineColor = Color.FromArgb(128, 128, 128, 64);

    /// <summary>
    /// Height of the all-day row, given the largest number of all-day items on any single day in it.
    /// Always leaves room for at least one item, so the row keeps a steady height when moving between empty weeks.
    /// </summary>
    public static int AllDayRowHeight(int maxItemsPerDay) => Math.Max(1, maxItemsPerDay) * AllDayCardSlotHeight;

    public static int TimeSpanYPosition(LocalTime startTime)
    {
        var minutesFromMidnight = startTime.Hour * MinutesInHour + startTime.Minute;
        return (int)(minutesFromMidnight * DaySpanItemHourHeight / (double)MinutesInHour);
    }

    public static int TimeSpanHeight(LocalTime startTime, LocalTime endTime)
    {
        var duration = Period.Between(startTime, endTime, PeriodUnits.Hours | PeriodUnits.Minutes);
        var durationInMinutes = duration.Hours * MinutesInHour + duration.Minutes;
        return (int)(durationInMinutes * DaySpanItemHourHeight / (double)MinutesInHour);
    }
}
