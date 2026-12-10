using Eto.Drawing;
using Eto.Forms;
using NodaTime;

namespace Someday.Desktop;

/// <summary>
/// Base class for one day's cell in a row of the day span view, such as a day column or an all-day cell.
/// Holds a background drawn behind the cell's event cards, and positions one card per item where the subclass says.
/// The cell stretches to the width it is given, and so do its background and cards.
/// </summary>
internal abstract class DayCellView<TItem> : PixelLayout
{
    private readonly Drawable _background;

    protected DayCellView(Drawable background, int height)
    {
        // Pin the base width. This will be scaled to fit the available space by TableLayout.
        // If this is not done, this control and its child controls will influence each other's widths in a feedback loop.
        Width = DaySpanViewHelpers.DayColumnBaseWidth;
        Height = height;

        _background = background;
        _background.Size = new Size(Width, Height);
        // Children are drawn in the order they were added, so adding the background first keeps it behind the cards.
        Add(_background, 0, 0);
    }

    public LocalDate Date { get; set; }

    public IReadOnlyList<TItem> Items
    {
        get;
        set
        {
            field = value;
            // Remove only the event cards, keeping the background
            foreach (var oldCard in Controls.OfType<EventCardView<TItem>>().ToList())
            {
                Remove(oldCard);
            }
            for (var i = 0; i < value.Count; i++)
            {
                var (card, y) = CreateCard(value[i], i);
                Add(card, 0, y);
            }

            OnCardsAdded();
            ShowAddedChildren();
        }
    } = [];

    /// <summary>
    /// Creates the card for the item at the given index in Items, and returns it along with the y position to place
    /// it at. The card's width and height must be set; the width is kept matched to the cell's width from then on.
    /// </summary>
    protected abstract (EventCardView<TItem> Card, int Y) CreateCard(TItem item, int index);

    /// <summary>
    /// Called after the cards for new Items have been added, which places them on top of every other child.
    /// Override to add back anything that must be drawn above the cards.
    /// </summary>
    protected virtual void OnCardsAdded()
    {
    }

    /// <summary>
    /// Workaround for an Eto bug on GTK3: PixelLayout.Add wraps each child in a container that it never shows,
    /// and GTK skips hidden widgets during layout, so children added after the window is shown never appear.
    /// (Children added before then are fine, because showing the window shows everything inside it.)
    /// Setting Visible makes Eto call ShowAll on this layout, which reaches the wrappers.
    /// Call this after adding any child.
    /// </summary>
    protected void ShowAddedChildren() => Visible = true;

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        // `Size` here is not the pinned base value, but the actual size of the control.
        _background.Size = Size;
        foreach (var card in Controls.OfType<EventCardView<TItem>>())
        {
            card.Width = Width;
        }
    }
}
