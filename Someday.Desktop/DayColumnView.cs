using Eto.Forms;
using NodaTime;
using Someday.Core.View;

namespace Someday.Desktop;

internal sealed class DayColumnView : PixelLayout
{
    private readonly DayColumnGridlineView _grid = new()
    {
        Width = DaySpanViewHelpers.DayColumnBaseWidth,
        Height = DaySpanViewHelpers.DayColumnHeight
    };

    public DayColumnView()
    {
        // Pin the base width. This will be scaled to fit the available space by TableLayout.
        // If this is not done, this control and its child controls will influence each other's widths in a feedback loop.
        Width = DaySpanViewHelpers.DayColumnBaseWidth;
        Height = DaySpanViewHelpers.DayColumnHeight;

        // Children are drawn in the order they were added, so adding the grid first keeps it behind the event cards.
        Add(_grid, 0, 0);
    }

    public LocalDate Date { get; set; }

    public IEnumerable<TimedDaySpanItem> Items
    {
        get;
        set
        {
            field = value;
            // Remove only the event cards, keeping the grid
            foreach (var oldItemView in Controls.OfType<DaySpanItemView>().ToList())
            {
                Remove(oldItemView);
            }
            foreach (var item in value)
            {
                var itemView = new DaySpanItemView
                {
                    Item = item,
                    Width = Width,
                    Height = DaySpanViewHelpers.TimeSpanHeight(item.SpanStartTime, item.SpanEndTime)
                };
                Add(itemView, 0, DaySpanViewHelpers.TimeSpanYPosition(item.SpanStartTime));
            }

            // Workaround for an Eto bug on GTK3: PixelLayout.Add wraps each child in a container that it never shows,
            // and GTK skips hidden widgets during layout, so children added after the window is shown never appear.
            // (Children added before then are fine, because showing the window shows everything inside it.)
            // Setting Visible makes Eto call ShowAll on this layout, which reaches the wrappers.
            Visible = true;
        }
    } = [];

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        // `Width` on the right side here is not the pinned base value, but the actual width of the control.
        _grid.Width = Width;
        foreach (var itemView in Controls.OfType<DaySpanItemView>())
        {
            itemView.Width = Width;
        }
    }
}
