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
    private readonly Collection<DayTitleView> _dayTitles =
        [.. Enumerable.Range(0, 7).Select(_ => new DayTitleView())];

    private readonly Collection<DayColumnView> _dayColumns =
        [.. Enumerable.Range(0, 7).Select(_ => new DayColumnView())];

    public EventCollection? Events
    {
        get;
        set
        {
            field = value;
            UpdateDayColumnsWithEvents();
        }
    }

    public DateTimeZone? TimeZone
    {
        get;
        set
        {
            field = value;
            UpdateDayColumnsWithEvents();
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
            UpdateDayColumnsWithEvents();
        }
    }

    private void UpdateDayColumnsWithEvents()
    {
        // If this method is called before all essential properties are set, return immediately without doing anything
        if (Events is not { } events || TimeZone is not { } timeZone) return;

        foreach (var dayColumn in _dayColumns)
        {
            dayColumn.Items = [];
        }
        var filteredEvents = TimedDaySpanItemsForWeek(events, StartDate, timeZone);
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
        
        var eventsRowScrollable = new Scrollable
        {
            Content = eventsRow,
            Border = BorderType.None,
            ExpandContentWidth = true,
            ExpandContentHeight = false
        };

        var mainLayout = new TableLayout
        {
            Rows =
            {
                headerRow,
                eventsRowScrollable
            }
        };

        Content = mainLayout;
    }
}