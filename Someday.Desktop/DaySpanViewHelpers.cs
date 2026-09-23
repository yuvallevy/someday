using NodaTime;

namespace Someday.Desktop;

internal static class DaySpanViewHelpers
{
    // Base width - arbitrary number, will be scaled to fit the available space by TableLayout
    public const int DayColumnBaseWidth = 48;

    // One hour will take up this much vertical space in the day span view
    private const int DaySpanItemHourHeight = 60;

    private const int MinutesInHour = 60;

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