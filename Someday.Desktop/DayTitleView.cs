using System.Globalization;
using Eto.Drawing;
using Eto.Forms;
using NodaTime;
using Someday.Core;
using Someday.Core.View;

namespace Someday.Desktop;

internal sealed class DayTitleView : Drawable
{
    private const int TitleHeight = 48;

    private static readonly Font WeekdayFont = new(SystemFont.Bold, 11f);
    private static readonly Font DayFont = new(SystemFont.Bold, 16f);

    private static readonly Color DayColor = SystemColors.ControlText;
    private static readonly Color SecondaryColor = new(DayColor.R, DayColor.G, DayColor.B, 0.6f);

    private const float LeftPadding = 12f;

    // Space between the weekday and day number
    private const float ItemGap = 16f;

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

        var dayInMonthTop = (Height - DayFont.LineHeight) / 2;
        var weekdayTop = (Height - WeekdayFont.LineHeight) / 2;
        var x = LeftPadding;

        var weekdayStr = CultureAwareFormatter.FormatShortWeekday(Date).ToUpper(CultureInfo.CurrentCulture);
        graphics.DrawText(WeekdayFont, SecondaryColor, x, weekdayTop, weekdayStr);
        x += graphics.MeasureString(WeekdayFont, weekdayStr).Width + ItemGap;

        var day = displayDate.Day.ToString(CultureInfo.CurrentCulture);
        graphics.DrawText(DayFont, DayColor, x, dayInMonthTop, day);
    }
}
