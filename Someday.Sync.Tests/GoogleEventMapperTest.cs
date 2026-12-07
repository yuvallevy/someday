using System.Linq;
using Google.Apis.Calendar.v3.Data;
using NodaTime;
using Someday.Core.EventTypes;
using Someday.Core.Recurrence;

namespace Someday.Sync.Tests;

public class GoogleEventMapperTest
{
    private const string EasternTimeZoneId = "America/New_York";
    private static readonly DateTimeZone EasternTime = DateTimeZoneProviders.Tzdb[EasternTimeZoneId];

    [Fact]
    public void Map_OneOffEvents_PassThroughAndCanceledOnesAreDropped()
    {
        var result = GoogleEventMapper.Map(
        [
            Timed("a", "Bookbinding class", At(2026, 11, 2, 11), At(2026, 11, 2, 12)),
            AllDay("b", "Polar expedition", "2026-11-03", "2026-11-04"),
            Timed("c", "Gym", At(2026, 11, 4, 9), At(2026, 11, 4, 10), status: "cancelled"),
        ]);

        // Canceled events are dropped - only "Bookbinding class" and "Polar expedition" remain
        Assert.Equal(["Bookbinding class", "Polar expedition"], result.Events.Select(remote => remote.Event.Name));
        Assert.Equal(["a", "b"], result.Events.Select(remote => remote.RemoteId));
        // No unsupported series in this test
        Assert.Empty(result.UnsupportedSeriesIds);
        var allDayEvent = Assert.IsType<AllDayEvent>(result.Events[1].Event);
        Assert.Equal(allDayEvent.StartDate, allDayEvent.EndDate); // Google's exclusive end date becomes inclusive
    }

    [Fact]
    public void Map_Series_GetsRecurrence()
    {
        // Studies are Monday at 7pm and last 2 hours
        var series = Timed("s", "Study on the Gospels", At(2026, 11, 2, 19), At(2026, 11, 2, 21));
        series.Recurrence = ["RRULE:FREQ=WEEKLY;BYDAY=MO"];

        var result = GoogleEventMapper.Map([series]);

        var primary = Assert.IsType<TimedEvent>(Assert.Single(result.Events).Event);
        var recurrence = Assert.IsType<Recurrence<TimedEvent>>(primary.Recurrence);
        Assert.Empty(recurrence.Set.ExcludedDates);

        var occurrences = RecurrenceExpander.Expand(primary,
                new LocalDate(2026, 11, 1),
                new LocalDate(2026, 11, 30))
            .Select(evt => evt.StartTime.LocalDateTime)
            .Order();
        Assert.Equal(
            [
                new LocalDateTime(2026, 11, 2, 19, 0),
                new LocalDateTime(2026, 11, 9, 19, 0),
                new LocalDateTime(2026, 11, 16, 19, 0),
                new LocalDateTime(2026, 11, 23, 19, 0),
                new LocalDateTime(2026, 11, 30, 19, 0)
            ],
            occurrences);
    }

    [Fact]
    public void Map_Series_GetsRecurrenceWithOverrides()
    {
        // Studies are normally Monday at 7pm, but one is moved to Tuesday at 6pm, another is canceled,
        // and a third one is excluded from the recurrence set
        var series = Timed("s", "Study on the Gospels", At(2026, 11, 2, 19), At(2026, 11, 2, 21));
        series.Recurrence = ["RRULE:FREQ=WEEKLY;BYDAY=MO", "EXDATE;TZID=America/New_York:20261123T190000"];
        var moved = Timed("s_20261109", "Study on the Gospels (moved)", At(2026, 11, 10, 18), At(2026, 11, 10, 20));
        moved.RecurringEventId = "s";
        moved.OriginalStartTime = DateTimeOf(At(2026, 11, 9, 19));
        var canceled = new Event
        {
            Id = "s_20261116", Status = "cancelled", RecurringEventId = "s",
            OriginalStartTime = DateTimeOf(At(2026, 11, 16, 19))
        };

        var result = GoogleEventMapper.Map([series, moved, canceled]);

        var primary = Assert.IsType<TimedEvent>(Assert.Single(result.Events).Event);
        var recurrence = Assert.IsType<Recurrence<TimedEvent>>(primary.Recurrence);
        Assert.Equal([new LocalDate(2026, 11, 23)], recurrence.Set.ExcludedDates);
        Assert.Equal("Study on the Gospels (moved)", recurrence.Overrides[new LocalDate(2026, 11, 9)]!.Name);
        Assert.Null(recurrence.Overrides[new LocalDate(2026, 11, 16)]);

        var occurrences = RecurrenceExpander.Expand(primary,
                new LocalDate(2026, 11, 1),
                new LocalDate(2026, 11, 30))
            .Select(evt => evt.StartTime.LocalDateTime)
            .Order();
        Assert.Equal(
            [
                new LocalDateTime(2026, 11, 2, 19, 0),
                new LocalDateTime(2026, 11, 10, 18, 0), // Moved from 2026-11-09 19:00
                // 2026-11-16 was supposed to happen, but was canceled
                // 2026-11-23 was excluded from the recurrence scheme from the get-go
                new LocalDateTime(2026, 11, 30, 19, 0)
            ],
            occurrences);
    }

    [Fact]
    public void Map_InstanceWithoutItsSeries_StandsAlone()
    {
        var moved = Timed("s_20261109", "Study on the Gospels (moved)", At(2026, 11, 10, 14), At(2026, 11, 10, 15));
        moved.RecurringEventId = "s";
        moved.OriginalStartTime = DateTimeOf(At(2026, 11, 9, 9));

        var result = GoogleEventMapper.Map([moved]);

        var standalone = Assert.IsType<TimedEvent>(Assert.Single(result.Events).Event);
        Assert.Null(standalone.Recurrence);
    }

    [Fact]
    public void Map_UnsupportedSeries_IsReportedWithoutItsInstances()
    {
        var series = Timed("s", "Hourly", At(2026, 11, 2, 9), At(2026, 11, 2, 10));
        series.Recurrence = ["RRULE:FREQ=HOURLY"];
        var instance = Timed("s_1", "Hourly (edited)", At(2026, 11, 2, 11), At(2026, 11, 2, 12));
        instance.RecurringEventId = "s";
        instance.OriginalStartTime = DateTimeOf(At(2026, 11, 2, 10));

        var result = GoogleEventMapper.Map([series, instance, Timed("a", "Meeting", At(2026, 11, 3, 9), At(2026, 11, 3, 10))]);

        // the hourly event is reported separately
        Assert.Equal(["s"], result.UnsupportedSeriesIds);
        Assert.Equal(["Meeting"], result.Events.Select(remote => remote.Event.Name));
    }

    [Fact]
    public void Map_AllDaySeries_InstanceChangedToTimed_StandsAloneAndCancelsItsOccurrence()
    {
        var series = AllDay("s", "Gym", "2026-11-02", "2026-11-03");
        series.Recurrence = ["RRULE:FREQ=DAILY;COUNT=3"];
        var timed = Timed("s_20261103", "Gym at 7", At(2026, 11, 3, 7), At(2026, 11, 3, 8));
        timed.RecurringEventId = "s";
        timed.OriginalStartTime = new EventDateTime { Date = "2026-11-03" };

        var result = GoogleEventMapper.Map([series, timed]);

        Assert.Equal(2, result.Events.Count);
        var primary = Assert.IsType<AllDayEvent>(result.Events[0].Event);
        Assert.Equal("s", result.Events[0].RemoteId);
        Assert.Null(primary.Recurrence!.Overrides[new LocalDate(2026, 11, 3)]);
        Assert.Equal("Gym at 7", Assert.IsType<TimedEvent>(result.Events[1].Event).Name);
        Assert.Equal("s_20261103", result.Events[1].RemoteId);
        Assert.Equal(
            [new LocalDate(2026, 11, 2), new LocalDate(2026, 11, 4)],
            RecurrenceExpander.Expand(primary, new LocalDate(2026, 11, 1), new LocalDate(2026, 11, 7))
                .Select(evt => evt.StartDate).Order());
    }

    private static ZonedDateTime At(int year, int month, int day, int hour) =>
        new LocalDateTime(year, month, day, hour, 0).InZoneLeniently(EasternTime);

    private static EventDateTime DateTimeOf(ZonedDateTime time) =>
        new() { DateTimeDateTimeOffset = time.ToDateTimeOffset(), TimeZone = EasternTimeZoneId };

    private static Event Timed(string id, string name, ZonedDateTime start, ZonedDateTime end, string status = "confirmed") =>
        new() { Id = id, Summary = name, Status = status, Start = DateTimeOf(start), End = DateTimeOf(end) };

    private static Event AllDay(string id, string name, string startDate, string exclusiveEndDate) => new()
    {
        Id = id, Summary = name, Status = "confirmed",
        Start = new EventDateTime { Date = startDate }, End = new EventDateTime { Date = exclusiveEndDate }
    };
}
