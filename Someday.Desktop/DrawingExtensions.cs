using Eto.Drawing;

namespace Someday.Desktop;

/// <summary>
/// Convenience methods for common drawing operations in custom Drawable views.
/// </summary>
internal static class DrawingExtensions
{
    extension(Graphics graphics)
    {
        /// <summary>
        /// Draws text on a single line, truncated with an ellipsis if necessary.
        /// </summary>
        public void DrawSingleLineText(Font font, Color color, string text, RectangleF bounds)
        {
            if (bounds.Width <= 0) return;

            using var brush = new SolidBrush(color);
            graphics.DrawText(font, brush, bounds, text, FormattedTextWrapMode.None, FormattedTextAlignment.Left,
                FormattedTextTrimming.CharacterEllipsis);
        }

        /// <summary>
        /// Draws a horizontal line with the given thickness starting at (x, y) and extending right by the given length.
        /// If thickness is 1, the line is drawn with a single pixel.
        /// </summary>
        public void DrawHorizontalLine(Color color, float x, float y, float length, float thickness = 1)
        {
            if (thickness > 1)
            {
                graphics.FillRectangle(color, new RectangleF(x, y - thickness / 2, length, thickness / 2));
            }
            else
            {
                FillWithoutAntiAlias(graphics, color, new RectangleF(x, y, length, 1));
            }
        }

        /// <summary>
        /// Draws a vertical line with the given thickness starting at (x, y) and extending down by the given length.
        /// If thickness is 1, the line is drawn with a single pixel.
        /// </summary>
        public void DrawVerticalLine(Color color, float x, float y, float length, float thickness = 1)
        {
            if (thickness > 1)
            {
                graphics.FillRectangle(color, new RectangleF(x - thickness / 2, y, thickness / 2, length));
            }
            else
            {
                FillWithoutAntiAlias(graphics, color, new RectangleF(x, y, 1, length));
            }
        }
    }

    extension(RectangleF rectangle)
    {
        /// <summary>
        /// Returns a copy of the rectangle shrunk inward by the given amount on each side,
        /// so the width shrinks by twice the horizontal amount and the height by twice the vertical amount.
        /// </summary>
        public RectangleF Deflate(float horizontal, float vertical) =>
            RectangleF.Inflate(rectangle, -horizontal, -vertical);
    }

    // A filled 1-pixel-wide rectangle is used rather than DrawLine, because a 1-pixel pen is centered on the line's
    // coordinates and so straddles two pixels. Antialiasing is turned off for the fill so the edges don't blur, then
    // restored to whatever it was before.
    private static void FillWithoutAntiAlias(Graphics graphics, Color color, RectangleF rectangle)
    {
        var antiAlias = graphics.AntiAlias;
        graphics.AntiAlias = false;
        graphics.FillRectangle(color, rectangle);
        graphics.AntiAlias = antiAlias;
    }
}
