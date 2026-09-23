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
            _weekdayLabel.Text = value.DayOfWeek.ToString();
            _dayLabel.Text = value.Day.ToString();
        }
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