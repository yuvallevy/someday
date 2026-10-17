using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// The header row shown above the calendar, independent of which kind of view (week, month, day) is below it.
/// </summary>
internal sealed class CalendarHeaderView : Panel
{
    private readonly Label _monthLabel = new()
    {
        Font = new Font(SystemFont.Bold, 14.0f),
        VerticalAlignment = VerticalAlignment.Center
    };

    public YearMonth? Month
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            if (value is not { } month) return;
            var monthName = CalendarMonth.MonthName(month.Month, month.Year, month.Calendar);
            _monthLabel.Text = $"{monthName} {month.Year}";
        }
    }

    public CalendarHeaderView()
    {
        Padding = new Padding(10, 6);
        Content = _monthLabel;
    }
}
