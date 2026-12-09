using System.Globalization;
using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core.View;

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
                Text = CultureAwareFormatter.FormatShortTime(time),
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
}
