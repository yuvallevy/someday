using System.Collections.Generic;
using System.Linq;
using Google.Apis.Calendar.v3.Data;
using NodaTime;
using Someday.Core.EventTypes;

namespace Someday.Sync.Tests;

public class GoogleEventMapperTest
{
    private const string EasternTimeZoneId = "America/New_York";
    private static readonly DateTimeZone EasternTime = DateTimeZoneProviders.Tzdb[EasternTimeZoneId];

    [Fact]
    public void Map_DropsCanceledEvents()
    {
        var events = new List<Event>
        {
            Timed("a", "Bookbinding class", At(2026, 11, 2, 11), At(2026, 11, 2, 12)),
            AllDay("b", "Polar expedition", "2026-11-03", "2026-11-04"),
            Timed("c", "Gym", At(2026, 11, 4, 9), At(2026, 11, 4, 10), status: "cancelled"),
        }.Select(GoogleEventMapper.MapSingleEvent).Where(e => e != null).ToList();

        // Canceled events are dropped - only "Bookbinding class" and "Polar expedition" remain
        Assert.Equal(["Bookbinding class", "Polar expedition"], events.Select(evt => evt.Name));
        var allDayEvent = Assert.IsType<AllDayEvent>(events[1]);
        Assert.Equal(allDayEvent.StartDate, allDayEvent.EndDate); // Google's exclusive end date becomes inclusive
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
