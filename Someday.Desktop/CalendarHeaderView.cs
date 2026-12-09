using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// The header row shown above the calendar, independent of which kind of view (week, month, day) is below it.
/// </summary>
internal sealed class CalendarHeaderView : Panel
{
    private const float NormalOpacity = 0.5f;
    private const float HoverOpacity = 1.0f;
    private static readonly Color LinkBaseColor = SystemColors.ControlText;
    private static readonly Color LinkColor = new Color(LinkBaseColor.R, LinkBaseColor.G, LinkBaseColor.B, NormalOpacity);
    private static readonly Color LinkHoverColor = new Color(LinkBaseColor.R, LinkBaseColor.G, LinkBaseColor.B, HoverOpacity);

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
            Render();
        }
    }

    /// <summary>
    /// The calendar currently displayed. VisibleDateRange must be in its calendar system.
    /// </summary>
    public CalendarVariant? Calendar
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            Render();
        }
    }

    /// <summary>
    /// The calendars the user can switch between.
    /// Each one other than the currently selected one gets a link to switch to it.
    /// </summary>
    public IReadOnlyList<CalendarVariant>? AvailableCalendars
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            Render();
        }
    }

    private readonly Button _todayButton = new() { Text = "Today" };
    private readonly Button _previousButton = new() { Text = "<", MinimumSize = new Size(30, 0) };
    private readonly Button _nextButton = new() { Text = ">", MinimumSize = new Size(30, 0) };

    public event EventHandler? TodayClicked;
    public event EventHandler? PreviousClicked;
    public event EventHandler? NextClicked;
    public event EventHandler<CalendarVariant>? CalendarSelected;

    private readonly StackLayout _alternativesLayout = new()
    {
        Orientation = Orientation.Horizontal,
        VerticalContentAlignment = VerticalAlignment.Center,
        Spacing = 10
    };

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
            Items = { _todayButton, _previousButton, _nextButton, _monthLabel, _alternativesLayout }
        };
    }

    /// <summary>
    /// Updates the month caption and rebuilds the links from scratch. There are only a handful of links, and this
    /// avoids keeping a calendar-to-link map in sync.
    /// </summary>
    private void Render()
    {
        _alternativesLayout.Items.Clear();
        if (VisibleDateRange is not var (start, end) || Calendar is not { } currentCalendar) return;

        _monthLabel.Text = Caption(currentCalendar);
        foreach (var calendar in AvailableCalendars ?? [])
        {
            if (calendar == currentCalendar) continue;
            var link = new LinkButton
            {
                Text = Caption(calendar),
                TextColor = LinkColor,
                Font = new Font(SystemFont.Bold, 10.0f),
                Style = "no-underline"
            };
            link.Click += (_, _) => CalendarSelected?.Invoke(this, calendar);
            link.MouseEnter += (sender, e) => link.TextColor = LinkHoverColor;
            link.MouseLeave += (sender, e) => link.TextColor = LinkColor;
            _alternativesLayout.Items.Add(link);
        }

        string Caption(CalendarVariant calendar) =>
            CultureAwareFormatter.FormatYearMonthRange(calendar.DisplayDate(start), calendar.DisplayDate(end));
    }
}
