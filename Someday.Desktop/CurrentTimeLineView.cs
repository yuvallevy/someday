using Eto.Drawing;
using Eto.Forms;

namespace Someday.Desktop;

/// <summary>
/// Marker for the current time in today's day column.
/// </summary>
internal sealed class CurrentTimeLineView : Drawable
{
    private static readonly Color MarkerColor = Color.FromArgb(240, 68, 56);

    private const float LineThickness = 2f;
    private const float TriangleHeight = 10f;
    private const float TriangleWidth = 8f;

    public const int ViewHeight = (int)TriangleHeight;

    /// <summary>
    /// Distance from the top of this view to the center of the line.
    /// Normally half the view's height, but not when the view is pushed down or up to stay inside the column
    /// near midnight.
    /// </summary>
    public float LineY
    {
        get;
        set
        {
            field = value;
            Invalidate();
        }
    } = ViewHeight / 2f;

    public CurrentTimeLineView()
    {
        Height = ViewHeight;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.AntiAlias = true;

        graphics.DrawHorizontalLine(MarkerColor, x: 0, y: LineY, length: Width, thickness: LineThickness);
        graphics.FillPolygon(MarkerColor,
            new PointF(0, LineY - TriangleHeight / 2),
            new PointF(TriangleWidth, LineY),
            new PointF(0, LineY + TriangleHeight / 2));
    }
}
