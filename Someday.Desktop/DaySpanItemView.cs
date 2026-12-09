using Eto.Drawing;
using Eto.Forms;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// A single timed event in a day column, drawn as a rounded card showing the event's name and time.
/// </summary>
internal sealed class DaySpanItemView : Drawable
{
    private static readonly Font TitleFont = new(SystemFont.Bold, 10.0f);
    private static readonly Font TimeFont = new(SystemFont.Default, 10.0f);

    private static readonly Color FillColor = Color.FromArgb(61, 37, 73);
    private static readonly Color BorderColor = Color.FromArgb(85, 58, 99);
    private static readonly Color TitleColor = Color.FromArgb(234, 217, 245);
    private static readonly Color TimeColor = Color.FromArgb(196, 174, 212);

    // Space between the card and the edges of its slot
    private const float HorizontalMargin = 6f;
    private const float VerticalMargin = 2f;

    // Space between the card's border and its text
    private const float HorizontalPadding = 10f;
    private const float VerticalPadding = 6f;

    private const float CornerRadius = 6f;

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
        graphics.AntiAlias = true;

        var card = new RectangleF(HorizontalMargin, VerticalMargin,
            Width - 2 * HorizontalMargin, Height - 2 * VerticalMargin);

        var outline = GraphicsPath.GetRoundRect(new RectangleF(card.X, card.Y, card.Width - 1, card.Height - 1),
            CornerRadius);
        graphics.FillPath(FillColor, outline);
        using var borderPen = new Pen(BorderColor);
        graphics.DrawPath(borderPen, outline);

        var content = Contract(card, HorizontalPadding, VerticalPadding);

        using var titleBrush = new SolidBrush(TitleColor);
        var titleBounds = new RectangleF(content.X, content.Y, content.Width, TitleFont.LineHeight);
        graphics.DrawText(TitleFont, titleBrush, titleBounds, Item.Name);

        var timeText = CultureAwareFormatter.FormatTimeRange(Item.EventStartTime.TimeOfDay, Item.EventEndTime.TimeOfDay);
        using var timeBrush = new SolidBrush(TimeColor);
        var timeBounds =
            new RectangleF(content.X, content.Y + TitleFont.LineHeight, content.Width, TimeFont.LineHeight);
        graphics.DrawText(TimeFont, timeBrush, timeBounds, timeText);
    }

    private static RectangleF Contract(RectangleF rectangleF, float horizontal, float vertical) =>
        new(rectangleF.X + horizontal, rectangleF.Y + vertical, rectangleF.Width - 2 * horizontal, rectangleF.Height - 2 * vertical);
}
