using Eto.Forms;
using NodaTime;
using Someday.Core.View;

namespace Someday.Desktop;

internal sealed class DayColumnView : PixelLayout
{
    public DayColumnView()
    {
        // Pin the base width. This will be scaled to fit the available space by TableLayout.
        // If this is not done, this control and its child controls will influence each other's widths in a feedback loop.
        Width = DaySpanViewHelpers.DayColumnBaseWidth;
        Height = DaySpanViewHelpers.DayColumnHeight;
    }

    public LocalDate Date { get; set; }

    public IEnumerable<TimedDaySpanItem> Items
    {
        get;
        set
        {
            field = value;
            RemoveAll();
            foreach (var item in value)
            {
                var itemView = new DaySpanItemView
                {
                    Item = item,
                    Width = Width,
                    Height = DaySpanViewHelpers.TimeSpanHeight(item.StartTime, item.EndTime)
                };
                Add(itemView, 0, DaySpanViewHelpers.TimeSpanYPosition(item.StartTime));
            }
        }
    } = [];

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        foreach (var itemView in Controls.OfType<DaySpanItemView>())
        {
            // `Width` on the right side here is not the pinned base value, but the actual width of the control.
            itemView.Width = Width;
        }
    }
}