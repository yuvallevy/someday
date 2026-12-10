using Eto.Drawing;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// A single all-day event in the all-day row, drawn as a rounded card showing the event's name on one line.
/// </summary>
internal sealed class AllDayEventCardView : EventCardView<AllDayDaySpanItem>
{
    protected override void DrawContent(Graphics graphics, RectangleF card, RectangleF content)
    {
        graphics.DrawSingleLineText(TitleFont, TitleColor, Item.Name,
            new RectangleF(content.X, CenteredTop(card, TitleFont.LineHeight), content.Width, TitleFont.LineHeight));
    }
}
