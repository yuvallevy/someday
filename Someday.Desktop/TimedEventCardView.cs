using Eto.Drawing;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// A single timed event in a day column, drawn as a rounded card showing the event's name and time.
/// Tall cards show the name with the start and end times on the line below it.
/// Cards too short for two lines show the name and start time side by side.
/// </summary>
internal sealed class TimedEventCardView : EventCardView<TimedDaySpanItem>
{
    // Space between the name and the start time in the single-line layout
    private const float InlineTimeGap = 8f;

    protected override void DrawContent(Graphics graphics, RectangleF card, RectangleF content)
    {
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
        graphics.DrawSingleLineText(TitleFont, TitleColor, Item.Name,
            new RectangleF(content.X, content.Y, content.Width, TitleFont.LineHeight));

        var timeText = CultureAwareFormatter.FormatTimeRange(Item.EventStartTime.TimeOfDay, Item.EventEndTime.TimeOfDay);
        graphics.DrawSingleLineText(TimeFont, TimeColor, timeText,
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
        var top = CenteredTop(card, lineHeight);

        graphics.DrawSingleLineText(TitleFont, TitleColor, Item.Name,
            new RectangleF(content.X, top, titleWidth, lineHeight));
        graphics.DrawSingleLineText(TimeFont, TimeColor, timeText,
            new RectangleF(content.X + titleWidth + InlineTimeGap, top, timeWidth, lineHeight));
    }
}
