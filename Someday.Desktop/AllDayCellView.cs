using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// One day's cell in the all-day row, with that day's all-day events stacked top to bottom in the order given.
/// </summary>
internal sealed class AllDayCellView() :
    DayCellView<AllDayDaySpanItem>(new AllDayGridlineView(), DaySpanViewHelpers.AllDayRowHeight(0))
{
    protected override (EventCardView<AllDayDaySpanItem> Card, int Y) CreateCard(AllDayDaySpanItem item, int index)
    {
        var card = new AllDayEventCardView
        {
            Item = item,
            Width = Width,
            Height = DaySpanViewHelpers.AllDayCardSlotHeight
        };
        return (card, index * DaySpanViewHelpers.AllDayCardSlotHeight);
    }
}
