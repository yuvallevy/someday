using Eto.Drawing;
using Eto.Forms;
using Someday.Core.View;

namespace Someday.Desktop;

internal sealed class DaySpanItemView : Drawable
{
    public required TimedDaySpanItem Item
    {
        get;
        set
        {
            field = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.FillRectangle(Brushes.Green, new RectangleF(0, 0, Width, Height));
        graphics.DrawText(SystemFonts.Default(), Brushes.White, new PointF(4, 4), Item.Name);
    }
}