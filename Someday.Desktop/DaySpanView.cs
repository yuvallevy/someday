using System.Collections.ObjectModel;
using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core;
using Someday.Core.View;
using static Someday.Core.View.CalendarViewContent;

namespace Someday.Desktop;

/// <summary>
/// A view that displays a span of days.
/// Primarily used for week views, but can be adapted for any range of days.
/// </summary>
public sealed class DaySpanView : Panel
{
    private readonly Collection<DayTitle> _dayTitles =
        [.. Enumerable.Range(0, 7).Select(_ => new DayTitle())];

    private readonly Collection<DayColumnView> _dayColumns =
        [.. Enumerable.Range(0, 7).Select(_ => new DayColumnView())];

    public readonly DateTimeZone TimeZone = DateTimeZoneProviders.Tzdb["America/New_York"];

    public EventCollection? Events
    {
        get;
        set
        {
            field = value;
            if (value is null) return;
            UpdateDayColumnsWithEvents(value);
        }
    }

    public LocalDate StartDate
    {
        get;
        set
        {
            field = value;
            for (var i = 0; i < 7; i++)
            {
                var date = field.PlusDays(i);
                _dayTitles[i].Date = date;
                _dayColumns[i].Date = date;
            }
            if (Events is not null) UpdateDayColumnsWithEvents(Events);
        }
    }

    private void UpdateDayColumnsWithEvents(EventCollection events)
    {
        foreach (var dayColumn in _dayColumns)
        {
            dayColumn.Items = [];
        }
        var filteredEvents = TimedDaySpanItemsForWeek(events, StartDate, TimeZone);
        var timedItemsGroupedByDate = filteredEvents
            .OfType<TimedDaySpanItem>()
            .GroupBy(item => item.Date);
        foreach (var group in timedItemsGroupedByDate)
        {
            var date = group.Key;
            var dayColumn = _dayColumns.FirstOrDefault(dc => dc.Date == date);
            dayColumn?.Items = group.ToList();
        }
    }

    public DaySpanView()
    {
        var headerRow = TableLayout.Horizontal(
            _dayTitles.Count,
            // Use scaleWidth so the width given in DayTitle acts only as a base width to be scaled proportionally.
            [.. _dayTitles.Select(dayTitle => new TableCell(dayTitle, scaleWidth: true))]
        );
        headerRow.Spacing = new Size(0, 0);

        var eventsRow = TableLayout.Horizontal(
            _dayColumns.Count,
            [.. _dayColumns.Select(dayColumn => new TableCell(dayColumn, scaleWidth: true))]
        );
        eventsRow.Spacing = new Size(0, 0);

        var mainLayout = new TableLayout
        {
            Rows =
            {
                headerRow,
                eventsRow
            }
        };

        Content = mainLayout;
    }
}

internal static class DaySpanViewHelpers
{
    // Base width - arbitrary number, will be scaled to fit the available space by TableLayout
    public const int DayColumnBaseWidth = 48;

    // One hour will take up this much vertical space in the day span view
    private const int DaySpanItemHourHeight = 60;

    private const int MinutesInHour = 60;

    public static int TimeSpanYPosition(LocalTime startTime)
    {
        var minutesFromMidnight = startTime.Hour * MinutesInHour + startTime.Minute;
        return (int)(minutesFromMidnight * DaySpanItemHourHeight / (double)MinutesInHour);
    }

    public static int TimeSpanHeight(LocalTime startTime, LocalTime endTime)
    {
        var duration = Period.Between(startTime, endTime, PeriodUnits.Hours | PeriodUnits.Minutes);
        var durationInMinutes = duration.Hours * MinutesInHour + duration.Minutes;
        return (int)(durationInMinutes * DaySpanItemHourHeight / (double)MinutesInHour);
    }
}

internal sealed class DayColumnView : PixelLayout
{
    public DayColumnView()
    {
        // Pin the base width. This will be scaled to fit the available space by TableLayout.
        // If this is not done, this control and its child controls will influence each other's widths in a feedback loop.
        Width = DaySpanViewHelpers.DayColumnBaseWidth;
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

internal sealed class DaySpanItemView : Drawable
{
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
        graphics.FillRectangle(Brushes.Green, new RectangleF(0, 0, Width, Height));
        graphics.DrawText(SystemFonts.Default(), Brushes.White, new PointF(4, 4), Item.Name);
    }
}

internal sealed class DayTitle : StackLayout
{
    private readonly Label _weekdayLabel = new()
    {
        TextAlignment = TextAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly Label _dayLabel = new()
    {
        TextAlignment = TextAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };

    public LocalDate Date
    {
        get;
        set
        {
            field = value;
            _weekdayLabel.Text = value.DayOfWeek.ToString();
            _dayLabel.Text = value.Day.ToString();
        }
    }

    public DayTitle()
    {
        Orientation = Orientation.Vertical;
        Spacing = 4;
        HorizontalContentAlignment = HorizontalAlignment.Center;
        VerticalContentAlignment = VerticalAlignment.Center;

        Width = DaySpanViewHelpers.DayColumnBaseWidth;

        Items.Add(_weekdayLabel);
        Items.Add(_dayLabel);
    }
}