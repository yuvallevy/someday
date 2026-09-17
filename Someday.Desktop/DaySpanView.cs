using System.Collections.ObjectModel;
using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core;
using Label = Eto.Forms.Label;
using Orientation = Eto.Forms.Orientation;

namespace Someday.Desktop;

/// <summary>
/// A view that displays a span of days.
/// Primarily used for week views, but can be adapted for any range of days.
/// </summary>
public sealed class DaySpanView : Panel
{
    private readonly Collection<DayTitle> _dayTitles =
        [.. Enumerable.Range(0, 7).Select(i => new DayTitle())];

    public required EventCollection Events { get; set; }
    public required LocalDate StartDate
    {
        get;
        set
        {
            field = value;
            for (var i = 0; i < 7; i++)
            {
                _dayTitles[i].Date = field.PlusDays(i);
            }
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

        Content = headerRow;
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

        // Base width - arbitrary number, will be scaled to fit the available space by TableLayout
        Width = 48;

        Items.Add(_weekdayLabel);
        Items.Add(_dayLabel);
    }
}