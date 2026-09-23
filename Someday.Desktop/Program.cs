using NodaTime;
using Someday.Core;
using Someday.Core.EventTypes;

namespace Someday.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var viewModel = new MainViewModel
        {
            Events = new EventCollection(new List<IEvent>
            {
                new TimedEvent(
                    "Sample Event",
                    "This is a sample event.",
                    new ZonedDateTime(new LocalDateTime(2026, 9, 14, 6, 0, 0, 0, CalendarSystem.Gregorian), DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4)),
                    new ZonedDateTime(new LocalDateTime(2026, 9, 14, 7, 0, 0, 0, CalendarSystem.Gregorian), DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4))
                ),
                new TimedEvent(
                    "Sample event with longer name",
                    "This is a sample event.",
                    new ZonedDateTime(new LocalDateTime(2026, 9, 15, 7, 15, 0, 0, CalendarSystem.Gregorian), DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4)),
                    new ZonedDateTime(new LocalDateTime(2026, 9, 15, 8, 45, 0, 0, CalendarSystem.Gregorian), DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4))
                )
            }),
            TimeZone = DateTimeZoneProviders.Tzdb["America/Los_Angeles"],
            StartDate = new LocalDate(2026, 9, 13, CalendarSystem.Gregorian)
        };

        var application = new Eto.Forms.Application();
        var mainForm = new MainForm
        {
            DataContext = viewModel
        };
        application.Run(mainForm);
    }
}