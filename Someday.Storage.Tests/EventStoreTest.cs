using Microsoft.Data.Sqlite;
using NodaTime;
using NodaTime.TimeZones;
using Someday.Core;
using Someday.Core.EventTypes;
using Someday.Core.Recurrence;

namespace Someday.Storage.Tests;

public sealed class EventStoreTest : IDisposable
{
    private static readonly DateTimeZone EasternTime = DateTimeZoneProviders.Tzdb["America/New_York"];
    private static readonly CalendarSystem Hebrew = CalendarSystem.HebrewCivil;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"someday-test-{Guid.NewGuid():N}.db");
    private readonly EventStore _store;
    private readonly Guid _calendarId;

    public EventStoreTest()
    {
        _store = new EventStore(_path);
        _calendarId = _store.GetOrCreateCalendar("google", null, "primary");
    }

    public void Dispose()
    {
        // Pooled connections keep the file open until cleared
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }

    [Fact]
    public void NewDatabase_IsAtTheCurrentSchemaVersion()
    {
        using (var connection = new SqliteConnection($"Data Source={_path}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version";
            Assert.Equal((long)Schema.CurrentVersion, command.ExecuteScalar());
        }

        var reopened = new EventStore(_path);
        Assert.Equal(_calendarId, reopened.GetOrCreateCalendar("google", null, "primary"));
    }

    [Fact]
    public void GetOrCreateCalendar_DifferentIdentity_CreatesAnother()
    {
        Assert.NotEqual(_calendarId, _store.GetOrCreateCalendar("google", "someone", "primary"));
        Assert.NotEqual(_calendarId, _store.GetOrCreateCalendar("google", null, "holidays"));
    }

    [Fact]
    public void OneOffEvents_RoundTrip()
    {
        var timed = new TimedEvent("Bookbinding class", "Bring glue", At(2026, 11, 2, 11), At(2026, 11, 2, 12));
        // 14 Adar I 5787, a date only a leap year has
        var allDay = new AllDayEvent("Purim Katan", "", new LocalDate(5787, 6, 14, Hebrew), new LocalDate(5787, 6, 14, Hebrew));

        _store.WriteEvents(_calendarId, [new RemoteEvent("a", "etag-a", timed), new RemoteEvent("b", null, allDay)]);
        var loaded = _store.LoadAll();

        Assert.Equal(timed, Assert.Single(loaded.OfType<TimedEvent>()));
        var loadedAllDay = Assert.Single(loaded.OfType<AllDayEvent>());
        Assert.Equal(allDay, loadedAllDay);
        Assert.Same(Hebrew, loadedAllDay.StartDate.Calendar);
    }

    [Fact]
    public void TimedEvent_InRepeatedHour_KeepsItsInstant()
    {
        // 1:30 happens twice in New York on 2026-11-01; this is the second one, at -05:00.
        var start = new LocalDateTime(2026, 11, 1, 1, 30).InZone(EasternTime,
            Resolvers.CreateMappingResolver(Resolvers.ReturnLater, Resolvers.ThrowWhenSkipped));
        Assert.Equal(Offset.FromHours(-5), start.Offset);
        var evt = new TimedEvent("Night shift", "", start, start.PlusHours(1));

        _store.WriteEvents(_calendarId, [new RemoteEvent("a", null, evt)]);

        var loaded = Assert.IsType<TimedEvent>(Assert.Single(_store.LoadAll()));
        Assert.Equal(start.ToInstant(), loaded.StartTime.ToInstant());
        Assert.Equal(evt, loaded);
    }

    [Fact]
    public void TimedSeries_RoundTripsWithEditedAndCanceledOverrides()
    {
        var series = WeeklyStudy();

        _store.WriteEvents(_calendarId, [new RemoteEvent("s", null, series)]);

        var loaded = Assert.IsType<TimedEvent>(Assert.Single(_store.LoadAll()));
        Assert.Equal(series with { Recurrence = null }, loaded with { Recurrence = null });
        Assert.Equal(series.Recurrence!.Set, loaded.Recurrence!.Set);
        Assert.Equal(series.Recurrence.Overrides.OrderBy(pair => pair.Key), loaded.Recurrence.Overrides.OrderBy(pair => pair.Key));
    }

    [Fact]
    public void HebrewSeries_KeepsItsCalendarAndOverrideDates()
    {
        // Yearly on 8 Adar I, moved to 8 Adar in years without one; one year canceled.
        var start = new LocalDate(5787, 6, 8, Hebrew);
        var canceledDate = new LocalDate(5790, 6, 8, Hebrew); // 5790 is a leap year
        var series = new AllDayEvent("Anniversary", "", start, start)
        {
            Recurrence = new Recurrence<AllDayEvent>(
                RecurrenceLineParser.ParseForAllDayEvent(["RRULE:RSCALE=HEBREW;FREQ=YEARLY;BYMONTH=5L;BYMONTHDAY=8;SKIP=FORWARD"]),
                new Dictionary<LocalDate, AllDayEvent?> { [canceledDate] = null })
        };

        _store.WriteEvents(_calendarId, [new RemoteEvent("s", null, series)]);

        var loaded = Assert.IsType<AllDayEvent>(Assert.Single(_store.LoadAll()));
        Assert.Equal(start, loaded.StartDate);
        Assert.Equal(series.Recurrence.Set, loaded.Recurrence!.Set);
        Assert.Equal([canceledDate], loaded.Recurrence.Overrides.Keys);
        Assert.Null(loaded.Recurrence.Overrides[canceledDate]);
    }

    [Fact]
    public void WriteEvents_KeepsIdsOfEventsStillPresent_AndDeletesTheRest()
    {
        var first = WeeklyStudy();
        var removed = new TimedEvent("Gym", "", At(2026, 11, 3, 7), At(2026, 11, 3, 8));
        _store.WriteEvents(_calendarId, [new RemoteEvent("s", null, first), new RemoteEvent("g", null, removed)]);

        // A fresh fetch maps the same Google events to new objects with new ids.
        var refetched = WeeklyStudy();
        Assert.NotEqual(first.Id, refetched.Id);
        _store.WriteEvents(_calendarId, [new RemoteEvent("s", null, refetched)]);

        var loaded = Assert.IsType<TimedEvent>(Assert.Single(_store.LoadAll()));
        Assert.Equal(first.Id, loaded.Id);
        var movedDate = new LocalDate(2026, 11, 9);
        Assert.Equal(first.Recurrence!.Overrides[movedDate]!.Id, loaded.Recurrence!.Overrides[movedDate]!.Id);
        // The removed event and the series' old override rows are gone: one series, one edited and one canceled override.
        Assert.Equal(3, CountRows());
    }

    [Fact]
    public void WriteEvents_LeavesOtherCalendarsAlone()
    {
        var otherCalendar = _store.GetOrCreateCalendar("google", null, "holidays");
        var holiday = new AllDayEvent("Holiday", "", new LocalDate(2026, 12, 25), new LocalDate(2026, 12, 25));
        _store.WriteEvents(otherCalendar, [new RemoteEvent("h", null, holiday)]);

        _store.WriteEvents(_calendarId, []);

        Assert.Equal(holiday, Assert.Single(_store.LoadAll()));
    }

    /// <summary>
    /// Mondays at 7pm; the 2026-11-09 occurrence moved to Tuesday 6pm, the 2026-11-16 one canceled,
    /// 2026-11-23 excluded, and an extra occurrence on Wednesday 2026-11-25.
    /// </summary>
    private static TimedEvent WeeklyStudy()
    {
        var start = At(2026, 11, 2, 19);
        return new TimedEvent("Study", "", start, At(2026, 11, 2, 21))
        {
            Recurrence = new Recurrence<TimedEvent>(
                RecurrenceLineParser.ParseForTimedEvent(
                    [
                        "RRULE:FREQ=WEEKLY;BYDAY=MO",
                        "EXDATE;TZID=America/New_York:20261123T190000",
                        "RDATE;TZID=America/New_York:20261125T190000"
                    ],
                    start),
                new Dictionary<LocalDate, TimedEvent?>
                {
                    [new LocalDate(2026, 11, 9)] = new("Study (moved)", "", At(2026, 11, 10, 18), At(2026, 11, 10, 20)),
                    [new LocalDate(2026, 11, 16)] = null
                })
        };
    }

    private static ZonedDateTime At(int year, int month, int day, int hour) =>
        new LocalDateTime(year, month, day, hour, 0).InZoneLeniently(EasternTime);

    private long CountRows()
    {
        using var connection = new SqliteConnection($"Data Source={_path}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM events";
        return (long)command.ExecuteScalar()!;
    }
}
