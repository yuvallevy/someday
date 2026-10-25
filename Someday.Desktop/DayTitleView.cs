using Eto.Forms;
using NodaTime;
using Someday.Core;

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

    /// <summary>
    /// The calendar to label the date in. Only matters for its day offset, since Date is already in its calendar system.
    /// </summary>
    public CalendarVariant? Calendar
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
        _dayLabel.Text = (Calendar?.DisplayDate(Date) ?? Date).Day.ToString();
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
