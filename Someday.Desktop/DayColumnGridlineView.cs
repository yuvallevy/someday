using Eto.Drawing;
using Eto.Forms;
using NodaTime;

namespace Someday.Desktop;

/// <summary>
/// The gridlines behind a day column's events.
/// Only draws the lines; events themselves are handled separately and are not child views of this.
/// </summary>
internal sealed class DayColumnGridlineView : Drawable
{
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;

        for (var hour = 0; hour < DaySpanViewHelpers.HoursInDay; hour++)
        {
            var y = DaySpanViewHelpers.TimeSpanYPosition(new LocalTime(hour, 0));
            graphics.DrawHorizontalLine(DaySpanViewHelpers.GridlineColor, 0, y, Width);
        }

        graphics.DrawVerticalLine(DaySpanViewHelpers.GridlineColor, 0, 0, Height);
    }
}
