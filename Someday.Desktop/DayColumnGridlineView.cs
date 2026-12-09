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
    private static readonly Color LineColor = Color.FromArgb(128, 128, 128, 64);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;

        // Disable antialiasing so lines are crisp
        graphics.AntiAlias = false;

        for (var hour = 0; hour < DaySpanViewHelpers.HoursInDay; hour++)
        {
            var y = DaySpanViewHelpers.TimeSpanYPosition(new LocalTime(hour, 0));
            graphics.FillRectangle(LineColor, 0, y, Width, 1);
        }

        graphics.FillRectangle(LineColor, 0, 0, 1, Height);
    }
}
