using Eto.Forms;
using NodaTime;

namespace Someday.Desktop;

internal sealed class DayTitleView : StackLayout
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
            UpdateLabels();
        }
    }

    public CalendarSystem? Calendar
    {
        get;
        set
        {
            field = value;
            UpdateLabels();
        }
    }

    private void UpdateLabels()
    {
        _weekdayLabel.Text = Date.DayOfWeek.ToString();
        if (Calendar != null) _dayLabel.Text = Date.WithCalendar(Calendar).Day.ToString();
    }

    public DayTitleView()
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
