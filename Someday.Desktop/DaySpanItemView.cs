using Eto.Drawing;
using Eto.Forms;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// A single timed event in a day column, drawn as a rounded card showing the event's name and time.
/// Tall cards show the name with the start and end times on the line below it.
/// Cards too short for two lines show the name and start time side by side.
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

    // Space between the name and the start time in the single-line layout
    private const float InlineTimeGap = 8f;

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
        if (card.Width <= 0 || card.Height <= 0) return;

        var outline = GraphicsPath.GetRoundRect(new RectangleF(card.X, card.Y, card.Width - 1, card.Height - 1),
            CornerRadius);
        graphics.FillPath(FillColor, outline);
        using var borderPen = new Pen(BorderColor);
        graphics.DrawPath(borderPen, outline);

        var content = Contract(card, HorizontalPadding, VerticalPadding);
        if (content.Width <= 0) return;

        if (content.Height >= TitleFont.LineHeight + TimeFont.LineHeight)
        {
            DrawStacked(graphics, content);
        }
        else
        {
            DrawInline(graphics, card, content);
        }
    }

    /// <summary>
    /// Draws the name on the first line and the start and end times on the second.
    /// </summary>
    private void DrawStacked(Graphics graphics, RectangleF content)
    {
        DrawLine(graphics, TitleFont, TitleColor, Item.Name,
            new RectangleF(content.X, content.Y, content.Width, TitleFont.LineHeight));

        var timeText = CultureAwareFormatter.FormatTimeRange(Item.EventStartTime.TimeOfDay, Item.EventEndTime.TimeOfDay);
        DrawLine(graphics, TimeFont, TimeColor, timeText,
            new RectangleF(content.X, content.Y + TitleFont.LineHeight, content.Width, TimeFont.LineHeight));
    }

    /// <summary>
    /// Draws the name and start time on a single line, vertically centered in the card.
    /// The start time always shows in full. If it is impossible to fit both, the time will be prioritized,
    /// and the name will be truncated with an ellipsis.
    /// </summary>
    private void DrawInline(Graphics graphics, RectangleF card, RectangleF content)
    {
        var timeText = CultureAwareFormatter.FormatShortTime(Item.EventStartTime.TimeOfDay);
        var timeWidth = graphics.MeasureString(TimeFont, timeText).Width;
        var titleWidth = Math.Min(graphics.MeasureString(TitleFont, Item.Name).Width,
            Math.Max(0, content.Width - InlineTimeGap - timeWidth));

        var lineHeight = Math.Max(TitleFont.LineHeight, TimeFont.LineHeight);
        var centerY = card.Y + (card.Height - lineHeight) / 2;

        DrawLine(graphics, TitleFont, TitleColor, Item.Name,
            new RectangleF(content.X, centerY, titleWidth, lineHeight));
        DrawLine(graphics, TimeFont, TimeColor, timeText,
            new RectangleF(content.X + titleWidth + InlineTimeGap, centerY, timeWidth, lineHeight));
    }

    /// <summary>
    /// Convenience method to draw a single line of text.
    /// </summary>
    private static void DrawLine(Graphics graphics, Font font, Color color, string text, RectangleF bounds)
    {
        if (bounds.Width <= 0)
        {
            return;
        }

        using var brush = new SolidBrush(color);
        graphics.DrawText(font, brush, bounds, text, FormattedTextWrapMode.None, FormattedTextAlignment.Left,
            FormattedTextTrimming.CharacterEllipsis);
    }

    private static RectangleF Contract(RectangleF rectangleF, float horizontal, float vertical) =>
        new(rectangleF.X + horizontal, rectangleF.Y + vertical, rectangleF.Width - 2 * horizontal, rectangleF.Height - 2 * vertical);
}
