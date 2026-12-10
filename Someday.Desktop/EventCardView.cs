using Eto.Drawing;
using Eto.Forms;

namespace Someday.Desktop;

/// <summary>
/// Base class for a single event drawn as a rounded card.
/// Draws the card's background and border, and leaves its text to the subclass.
/// </summary>
internal abstract class EventCardView<TItem> : Drawable
{
    protected static readonly Font TitleFont = new(SystemFont.Bold, 10.0f);
    protected static readonly Font TimeFont = new(SystemFont.Default, 10.0f);

    private static readonly Color FillColor = Color.FromArgb(61, 37, 73);
    private static readonly Color BorderColor = Color.FromArgb(85, 58, 99);
    protected static readonly Color TitleColor = Color.FromArgb(234, 217, 245);
    protected static readonly Color TimeColor = Color.FromArgb(196, 174, 212);

    // Space between the card and the edges of its slot
    private const float HorizontalMargin = 6f;
    private const float VerticalMargin = 2f;

    // Space between the card's border and its text
    private const float HorizontalPadding = 10f;
    private const float VerticalPadding = 6f;

    private const float CornerRadius = 6f;

    public required TItem Item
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

        var card = new RectangleF(Size).Deflate(HorizontalMargin, VerticalMargin);
        if (card.Width <= 0 || card.Height <= 0) return;

        var outline = GraphicsPath.GetRoundRect(new RectangleF(card.X, card.Y, card.Width - 1, card.Height - 1),
            CornerRadius);
        graphics.FillPath(FillColor, outline);
        using var borderPen = new Pen(BorderColor);
        graphics.DrawPath(borderPen, outline);

        var content = card.Deflate(HorizontalPadding, VerticalPadding);
        if (content.Width <= 0) return;

        DrawContent(graphics, card, content);
    }

    /// <summary>
    /// Draws the card's text. The card is the area inside the margins, where the background and border are drawn;
    /// the content is the area inside the card's padding, which has a positive width but may have no height
    /// on short cards.
    /// </summary>
    protected abstract void DrawContent(Graphics graphics, RectangleF card, RectangleF content);

    /// <summary>
    /// Returns the top of a line of the given height that is vertically centered in the card.
    /// Centers in the card rather than its content, since short cards have no room left for padding.
    /// </summary>
    protected static float CenteredTop(RectangleF card, float lineHeight) => card.Y + (card.Height - lineHeight) / 2;
}
