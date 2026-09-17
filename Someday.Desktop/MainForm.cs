using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core;
using Someday.Core.EventTypes;

namespace Someday.Desktop;

public sealed class MainForm : Form
{
    public MainForm()
    {
        Title = "Someday";
        ClientSize = new Size(700, 400);
        Content = new DaySpanView
        {
            Events = new EventCollection(new List<IEvent>
            {
                new TimedEvent(
                    "Sample Event",
                    "This is a sample event.",
                    new ZonedDateTime(new LocalDateTime(2026, 9, 13, 12, 0, 0, 0, CalendarSystem.Gregorian), DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4)),
                    new ZonedDateTime(new LocalDateTime(2026, 9, 13, 13, 0, 0, 0, CalendarSystem.Gregorian), DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4))
                )
            }),
            StartDate = new LocalDate(2026, 9, 13, CalendarSystem.Gregorian)
        };
    }
}