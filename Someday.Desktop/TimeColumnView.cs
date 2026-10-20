using System.Globalization;
using Eto.Drawing;
using Eto.Forms;
using NodaTime;

namespace Someday.Desktop;

/// <summary>
/// A column of hour labels shown to the left of the day columns, lined up with the same vertical scale.
/// </summary>
internal sealed class TimeColumnView : PixelLayout
{
    private const int LabelHeight = 16;

    public TimeColumnView()
    {
        Width = DaySpanViewHelpers.TimeColumnWidth;
        Height = DaySpanViewHelpers.DayColumnHeight;

        for (var hour = 0; hour < 24; hour++)
        {
            var time = new LocalTime(hour, 0);
            var label = new Label
            {
                Text = CultureAwareShortTime(time),
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Font = new Font(SystemFont.Bold, 9f),
                Width = DaySpanViewHelpers.TimeColumnWidth - 6,
                Height = LabelHeight
            };

            var y = Math.Max(0, DaySpanViewHelpers.TimeSpanYPosition(time) - LabelHeight / 2);
            Add(label, 0, y);
        }
    }

    /// <summary>
    /// Generates a culture-aware short time string representation of a given time to show in the time column.
    /// The format follows the current culture's settings, omitting minutes where AM/PM is present to save screen space.
    /// </summary>
    private static string CultureAwareShortTime(LocalTime time) => time.ToString(
        CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("h")
            // if using 12-hour time, show the hour and am/pm, no minutes (e.g. "8 AM", "11 PM")
            ? "h tt"
            // if using 24-hour time, use the default pattern for this culture
            : "t",
        CultureInfo.CurrentCulture);
}
