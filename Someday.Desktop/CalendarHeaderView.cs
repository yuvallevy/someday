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

    private readonly Button _todayButton = new() { Text = "Today" };
    private readonly Button _previousButton = new() { Text = "<", MinimumSize = new Size(30, 0) };
    private readonly Button _nextButton = new() { Text = ">", MinimumSize = new Size(30, 0) };

    public event EventHandler? TodayClicked;
    public event EventHandler? PreviousClicked;
    public event EventHandler? NextClicked;

    public CalendarHeaderView()
    {
        _todayButton.Click += (_, e) => TodayClicked?.Invoke(this, e);
        _previousButton.Click += (_, e) => PreviousClicked?.Invoke(this, e);
        _nextButton.Click += (_, e) => NextClicked?.Invoke(this, e);

        Padding = new Padding(10, 6);
        Content = new StackLayout
        {
            Orientation = Orientation.Horizontal,
            VerticalContentAlignment = VerticalAlignment.Center,
            Spacing = 6,
            Items = { _todayButton, _previousButton, _nextButton, _monthLabel }
        };
    }
}
