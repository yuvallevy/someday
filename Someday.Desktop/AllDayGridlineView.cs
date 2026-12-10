using Eto.Forms;

namespace Someday.Desktop;

/// <summary>
/// The gridlines behind an all-day cell's events: the separator from the previous day, and a line along the bottom
/// that divides the all-day row from the timed events below it.
/// </summary>
internal sealed class AllDayGridlineView : Drawable
{
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;

        graphics.DrawVerticalLine(DaySpanViewHelpers.GridlineColor, 0, 0, Height);
        graphics.DrawHorizontalLine(DaySpanViewHelpers.GridlineColor, 0, Height - 1, Width);
    }
}
