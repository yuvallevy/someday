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

    public (LocalDate Start, LocalDate End)? VisibleDateRange
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            if (value is null) return;

            var start = value.Value.Start;
            var end = value.Value.End;

            // Common case: displayed range falls within one month, e.g. "October 2026"
            if (start.Month == end.Month && start.Year == end.Year)
            {
                var monthName = CalendarMonth.MonthName(start);
                _monthLabel.Text = $"{monthName} {start.Year}";
            }
            else
            {
                var startMonthName = CalendarMonth.MonthName(start);
                var endMonthName = CalendarMonth.MonthName(end);
                _monthLabel.Text = start.Year == end.Year
                    // Displayed range spans two months in the same year, e.g. "October – November 2026"
                    ? $"{startMonthName} \u2013 {endMonthName} {start.Year}"
                    // Displayed range spans two months in different years, e.g. "December 2026 – January 2027"
                    : $"{startMonthName} {start.Year} \u2013 {endMonthName} {end.Year}";
            }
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
