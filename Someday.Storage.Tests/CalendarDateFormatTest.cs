using NodaTime;
using Someday.Core.Recurrence;

namespace Someday.Storage.Tests;

public class CalendarDateFormatTest
{
    private static readonly CalendarSystem Hebrew = CalendarSystem.HebrewCivil;

    // 5787 is a Hebrew leap year (13 months); 5786 is a common year (12 months).
    // NodaTime's civil numbering shifts every month from Adar on in a leap year; RSCALE numbering doesn't.
    [Theory]
    [InlineData(5787, 6, 14, "5787-05L-14")] // 14 Adar I
    [InlineData(5787, 7, 14, "5787-06-14")] // 14 Adar II
    [InlineData(5787, 8, 15, "5787-07-15")] // 15 Nisan
    [InlineData(5787, 13, 1, "5787-12-01")] // 1 Elul
    [InlineData(5786, 6, 14, "5786-06-14")] // 14 Adar
    [InlineData(5786, 7, 15, "5786-07-15")] // 15 Nisan
    [InlineData(5786, 12, 1, "5786-12-01")] // 1 Elul
    public void HebrewDates_UseRScaleMonthsAndRoundTrip(int year, int civilMonth, int day, string expected)
    {
        var date = new LocalDate(year, civilMonth, day, Hebrew);

        Assert.Equal(expected, CalendarDateFormat.FormatDate(date));
        Assert.Equal(date, CalendarDateFormat.ParseDate(expected, Hebrew));
    }

    [Fact]
    public void ParseDate_LeapMonthInCommonYear_Throws()
    {
        Assert.Throws<FormatException>(() => CalendarDateFormat.ParseDate("5786-05L-14", Hebrew));
    }

    [Fact]
    public void ParseDate_DayPastEndOfMonth_Throws()
    {
        Assert.Throws<FormatException>(() => CalendarDateFormat.ParseDate("2026-02-30", CalendarSystem.Iso));
    }

    public static TheoryData<CalendarSystem> StorableCalendars =>
    [
        CalendarSystem.Iso, CalendarSystem.HebrewCivil, CalendarSystem.PersianAstronomical,
        CalendarSystem.UmAlQura, RScale.IslamicCivil, RScale.IslamicTabularAstronomical
    ];

    [Theory]
    [MemberData(nameof(StorableCalendars))]
    public void Dates_RoundTripInTheirOwnCalendarSystem(CalendarSystem calendar)
    {
        var date = new LocalDate(2026, 11, 3).WithCalendar(calendar);

        var name = CalendarDateFormat.NameOf(calendar);
        var text = CalendarDateFormat.FormatDate(date);

        Assert.Equal(date, CalendarDateFormat.ParseDate(text, CalendarDateFormat.CalendarOf(name)));
    }

    [Fact]
    public void Gregorian_IsReadBackAsCalendarSystemIso()
    {
        var date = new LocalDate(2026, 11, 3, CalendarSystem.Gregorian);

        Assert.Equal("GREGORIAN", CalendarDateFormat.NameOf(CalendarSystem.Gregorian));
        Assert.Equal("2026-11-03", CalendarDateFormat.FormatDate(date));
        Assert.Same(CalendarSystem.Iso, CalendarDateFormat.CalendarOf("GREGORIAN"));
    }

    [Fact]
    public void PersianVariantsWithoutTheirOwnName_AreRefused()
    {
        Assert.Throws<NotSupportedException>(() => CalendarDateFormat.NameOf(CalendarSystem.PersianSimple));
        Assert.Throws<NotSupportedException>(() => CalendarDateFormat.NameOf(CalendarSystem.PersianArithmetic));
        Assert.Throws<NotSupportedException>(() =>
            CalendarDateFormat.FormatDate(new LocalDate(1405, 1, 1, CalendarSystem.PersianSimple)));
    }

    [Fact]
    public void DateTimes_RoundTrip()
    {
        var dateTime = new LocalDateTime(5787, 6, 14, 19, 30, 15, Hebrew);

        var text = CalendarDateFormat.FormatDateTime(dateTime);

        Assert.Equal("5787-05L-14T19:30:15", text);
        Assert.Equal(dateTime, CalendarDateFormat.ParseDateTime(text, Hebrew));
    }

    [Theory]
    [InlineData(5, 30, "+05:30")]
    [InlineData(-4, 0, "-04")]
    [InlineData(0, 0, "+00")]
    public void Offsets_RoundTrip(int hours, int minutes, string expected)
    {
        var offset = Offset.FromHoursAndMinutes(hours, minutes);

        Assert.Equal(expected, CalendarDateFormat.FormatOffset(offset));
        Assert.Equal(offset, CalendarDateFormat.ParseOffset(expected));
    }

    [Theory]
    [InlineData(-4)]
    [InlineData(-5)]
    public void ToZoned_RepeatedHour_PicksTheStoredOffset(int offsetHours)
    {
        // Clocks in New York go back from 2:00 to 1:00 on 2026-11-01, so 1:30 happens twice.
        var zone = DateTimeZoneProviders.Tzdb["America/New_York"];
        var local = new LocalDateTime(2026, 11, 1, 1, 30);

        var zoned = CalendarDateFormat.ToZoned(local, zone, Offset.FromHours(offsetHours));

        Assert.Equal(local, zoned.LocalDateTime);
        Assert.Equal(Offset.FromHours(offsetHours), zoned.Offset);
    }

    [Fact]
    public void ToZoned_SkippedHour_MovesForward()
    {
        // Clocks in New York jump from 2:00 to 3:00 on 2026-03-08, so 2:30 doesn't happen.
        var zone = DateTimeZoneProviders.Tzdb["America/New_York"];

        var zoned = CalendarDateFormat.ToZoned(new LocalDateTime(2026, 3, 8, 2, 30), zone, Offset.FromHours(-5));

        Assert.Equal(new LocalDateTime(2026, 3, 8, 3, 30), zoned.LocalDateTime);
    }
}
