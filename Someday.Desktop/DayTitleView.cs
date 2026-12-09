using System.Globalization;
using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// The title above a day column on a single line, e.g. WED 9 December or WED 29 Kislev
/// (month name shown depending on whether this is the first day of the span or of the month)
/// </summary>
internal sealed class DayTitleView : Drawable
{
    private const int TitleHeight = 48;

    private static readonly Font PrimaryFont = new(SystemFont.Bold, 16f);
    private static readonly Font SecondaryFont = new(SystemFont.Bold, 11f);

    private static readonly Color PrimaryColor = SystemColors.ControlText;
    private static readonly Color SecondaryColor = new(PrimaryColor.R, PrimaryColor.G, PrimaryColor.B, 0.6f);
    private static readonly Color TodayAccentColor = Color.FromArgb(110, 160, 235);
    private static readonly Color TodayFillColor = Color.FromArgb(43, 106, 200);
    private static readonly Color TodayPrimaryColor = Colors.White;

    private const float LeftPadding = 12f;
    private const float RightPadding = 8f;

    // Same as the day column gridlines, so the separator continues up through the header
    private static readonly Color SeparatorColor = Color.FromArgb(128, 128, 128, 64);

    // Space between the weekday, the day-of-month number and the month name
    private const float ItemGap = 16f;

    // Space between today's day-of-month number and the edges of its pill
    private const float PillHorizontalPadding = 9f;
    private const float PillVerticalPadding = 3f;

    // Below this width a month name would be little more than an ellipsis, so it is left out instead.
    // (note: this refers to the width of the month name view itself, not that of the entire day column)
    private const float MinMonthWidth = 24f;

    public LocalDate Date
    {
        get;
        set
        {
            field = value;
            Invalidate();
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
            Invalidate();
        }
    }

    /// <summary>
    /// Whether this is the first day shown in the span, which always gets a month name.
    /// </summary>
    public bool IsFirstDayOfSpan
    {
        get;
        set
        {
            field = value;
            Invalidate();
        }
    }

    public bool IsToday
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            Invalidate();
        }
    }

    public DayTitleView()
    {
        Width = DaySpanViewHelpers.DayColumnBaseWidth;
        Height = TitleHeight;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;

        // Crisp 1-pixel line, matching the gridlines in DayColumnGridView
        graphics.AntiAlias = false;
        graphics.FillRectangle(SeparatorColor, 0, 0, 1, Height);
        graphics.AntiAlias = true;

        var displayDate = Calendar?.DisplayDate(Date) ?? Date;

        // Align primary and secondary text almost vertically, with secondary text being a bit closer to the baseline
        var primaryTextTop = (Height - PrimaryFont.LineHeight) / 2;
        var secondaryTextTop = (Height - SecondaryFont.LineHeight) / 2 + 1;
        var x = LeftPadding;

        var weekdayStr = CultureAwareFormatter.FormatShortWeekday(Date).ToUpper(CultureInfo.CurrentCulture);
        graphics.DrawText(SecondaryFont, IsToday ? TodayAccentColor : SecondaryColor, x, secondaryTextTop, weekdayStr);
        x += graphics.MeasureString(SecondaryFont, weekdayStr).Width + ItemGap;

        var dayOfMonth = displayDate.Day.ToString(CultureInfo.CurrentCulture);
        var dayOfMonthWidth = graphics.MeasureString(PrimaryFont, dayOfMonth).Width;
        if (IsToday)
        {
            // The pill grows around the number rather than pushing it right, so numbers line up across columns
            var pillHeight = PrimaryFont.LineHeight + 2 * PillVerticalPadding;
            // The pill should never be taller than it is wide (looks weird)
            var pillWidth = Math.Max(pillHeight, dayOfMonthWidth + 2 * PillHorizontalPadding);
            var pill = new RectangleF(x - (pillWidth - dayOfMonthWidth) / 2, primaryTextTop - PillVerticalPadding,
                pillWidth, pillHeight);
            graphics.FillPath(TodayFillColor, GraphicsPath.GetRoundRect(pill, pillHeight / 2));
        }
        graphics.DrawText(PrimaryFont, IsToday ? TodayPrimaryColor : PrimaryColor, x, primaryTextTop, dayOfMonth);

        // If this is the first day of the span or the first day of the month, show the month name.
        // We can assume 1 is the first day of the month in all calendars we're dealing with.
        if (!IsFirstDayOfSpan && displayDate.Day != 1) return;

        var monthStr = CalendarMonth.MonthName(displayDate);
        // Start drawing the text a certain distance from the right based on its width so it's aligned to the right
        // (normally we could use FormattedTextAlignment.Right to achieve this in a simpler way, but that doesn't work
        // with FormattedTextTrimming.CharacterEllipsis)
        x = Math.Max(
            x + dayOfMonthWidth + ItemGap,
            Width - RightPadding - graphics.MeasureString(SecondaryFont, monthStr).Width
        );
        var monthWidth = Width - RightPadding - x;
        if (monthWidth < MinMonthWidth) return;

        using var monthBrush = new SolidBrush(SecondaryColor);
        graphics.DrawText(SecondaryFont, monthBrush,
            new RectangleF(x, secondaryTextTop, monthWidth, SecondaryFont.LineHeight),
            monthStr, FormattedTextWrapMode.None, FormattedTextAlignment.Left, FormattedTextTrimming.CharacterEllipsis);
    }
}
