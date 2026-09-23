using Eto.Drawing;
using Eto.Forms;
using Someday.Core.View;

namespace Someday.Desktop;

internal sealed class DaySpanItemView : Drawable
{
    private readonly Font _titleFont = new(SystemFont.Bold, 10.0f);
    private const float HorizontalPadding = 5.5f;
    private const float VerticalPadding = 2.5f;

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
        graphics.DrawText(_titleFont, Brushes.White,
            new RectangleF(HorizontalPadding, VerticalPadding, Width - 2 * HorizontalPadding,
                Height - 2 * VerticalPadding), Item.Name);
    }
}