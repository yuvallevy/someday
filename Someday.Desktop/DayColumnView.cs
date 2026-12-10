using NodaTime;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// One day's column of timed events, placed vertically by time of day over hourly gridlines.
/// Today's column also shows a line at the current time.
/// </summary>
internal sealed class DayColumnView() :
    DayCellView<TimedDaySpanItem>(new DayColumnGridlineView(), DaySpanViewHelpers.DayColumnHeight)
{
    private readonly CurrentTimeLineView _currentTimeLine = new();

    /// <summary>
    /// The current time, if this column is today. Null for any other day, which hides the current time line.
    /// </summary>
    public LocalTime? CurrentTime
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            UpdateCurrentTimeLine();
            ShowAddedChildren();
        }
    }

    protected override (EventCardView<TimedDaySpanItem> Card, int Y) CreateCard(TimedDaySpanItem item, int index)
    {
        var card = new TimedEventCardView
        {
            Item = item,
            Width = Width,
            Height = DaySpanViewHelpers.TimeSpanHeight(item.SpanStartTime, item.SpanEndTime)
        };
        return (card, DaySpanViewHelpers.TimeSpanYPosition(item.SpanStartTime));
    }

    // The new cards were added after the current time line, so bring the line back on top of them
    protected override void OnCardsAdded() => UpdateCurrentTimeLine();

    /// <summary>
    /// Removes the current time line and, if this column is today, adds it back as the last child at the current time.
    /// Adding it last keeps it drawn on top of the event cards.
    /// </summary>
    private void UpdateCurrentTimeLine()
    {
        if (_currentTimeLine.Parent == this) Remove(_currentTimeLine);
        if (CurrentTime is not { } time) return;

        // Center the view on the line, but keep it inside the column so it doesn't make the column taller near
        // midnight. When clamped, the line is drawn off-center in the view instead.
        var lineY = DaySpanViewHelpers.TimeSpanYPosition(time);
        var top = Math.Clamp(lineY - CurrentTimeLineView.ViewHeight / 2, 0,
            DaySpanViewHelpers.DayColumnHeight - CurrentTimeLineView.ViewHeight);
        _currentTimeLine.LineY = lineY - top;
        _currentTimeLine.Width = Width;
        Add(_currentTimeLine, 0, top);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        // `Width` here is not the pinned base value, but the actual width of the control.
        _currentTimeLine.Width = Width;
    }
}
