using System.Globalization;
using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core;
using Someday.Core.View;

namespace Someday.Desktop;

/// <summary>
/// The title above a day column on a single line, e.g. WED 9, with highlighting for today
/// </summary>
internal sealed class DayTitleView : Drawable
{
    private const int TitleHeight = 48;

    private static readonly Font WeekdayFont = new(SystemFont.Bold, 11f);
    private static readonly Font DayOfMonthFont = new(SystemFont.Bold, 16f);

    private static readonly Color DayOfMonthColor = SystemColors.ControlText;
    private static readonly Color SecondaryColor = new(DayOfMonthColor.R, DayOfMonthColor.G, DayOfMonthColor.B, 0.6f);
    private static readonly Color TodayAccentColor = Color.FromArgb(110, 160, 235);
    private static readonly Color TodayFillColor = Color.FromArgb(43, 106, 200);
    private static readonly Color TodayDayOfMonthColor = Colors.White;

    private const float LeftPadding = 12f;

    // Space between the weekday and day-of-month number
    private const float ItemGap = 16f;

    // Space between today's day-of-month number and the edges of its pill
    private const float PillHorizontalPadding = 9f;
    private const float PillVerticalPadding = 3f;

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

        var displayDate = Calendar?.DisplayDate(Date) ?? Date;

        var dayOfMonthTop = (Height - DayOfMonthFont.LineHeight) / 2;
        var weekdayTop = (Height - WeekdayFont.LineHeight) / 2;
        var x = LeftPadding;

        var weekdayStr = CultureAwareFormatter.FormatShortWeekday(Date).ToUpper(CultureInfo.CurrentCulture);
        graphics.DrawText(WeekdayFont, IsToday ? TodayAccentColor : SecondaryColor, x, weekdayTop, weekdayStr);
        x += graphics.MeasureString(WeekdayFont, weekdayStr).Width + ItemGap;

        var dayOfMonth = displayDate.Day.ToString(CultureInfo.CurrentCulture);
        var dayOfMonthWidth = graphics.MeasureString(DayOfMonthFont, dayOfMonth).Width;
        if (IsToday)
        {
            // The pill grows around the number rather than pushing it right, so numbers line up across columns
            var pillHeight = DayOfMonthFont.LineHeight + 2 * PillVerticalPadding;
            // The pill should never be taller than it is wide (looks weird)
            var pillWidth = Math.Max(pillHeight, dayOfMonthWidth + 2 * PillHorizontalPadding);
            var pill = new RectangleF(x - (pillWidth - dayOfMonthWidth) / 2, dayOfMonthTop - PillVerticalPadding,
                pillWidth, pillHeight);
            graphics.FillPath(TodayFillColor, GraphicsPath.GetRoundRect(pill, pillHeight / 2));
        }
        graphics.DrawText(DayOfMonthFont, IsToday ? TodayDayOfMonthColor : DayOfMonthColor, x, dayOfMonthTop, dayOfMonth);
    }
}
