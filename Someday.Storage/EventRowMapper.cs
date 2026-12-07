using NodaTime;
using Someday.Core;
using Someday.Core.EventTypes;
using Someday.Core.Recurrence;
using static Someday.Storage.CalendarDateFormat;

namespace Someday.Storage;

/// <summary>
/// A function that returns the ID of an existing row for a recurring event override,
/// if one exists.
/// </summary>
internal delegate Guid? ExistingIdFn(Guid seriesId, string recurrenceId);

internal static class EventRowMapper
{
    /// <summary>
    /// Converts an event to a set of rows representing itself and its overrides, if any.
    /// Receives an ID and a function returning existing IDs for overrides so that IDs are preserved across edits.
    /// </summary>
    public static IEnumerable<EventRow> ToRows(
        RemoteEvent remote, Guid id, Guid calendarId, ExistingIdFn existingOverrideId)
    {
        var seriesRow = ToRow(remote.Event, id, calendarId) with { RemoteId = remote.RemoteId, ETag = remote.ETag };
        IEnumerable<EventRow> overrideRows = remote.Event switch
        {
            // If the event is recurring, derive rows for its overrides
            TimedEvent { Recurrence: { } recurrence } => OverrideRows(recurrence.Overrides, seriesRow, existingOverrideId),
            AllDayEvent { Recurrence: { } recurrence } => OverrideRows(recurrence.Overrides, seriesRow, existingOverrideId),
            // If the event is not recurring, there are no overrides to worry about, just the event itself
            _ => []
        };
        return [seriesRow, .. overrideRows];
    }

    /// <summary>
    /// Rebuilds events from rows, attaching each override row to its series.
    /// </summary>
    public static IReadOnlyList<IEvent> FromRows(IReadOnlyCollection<EventRow> rows)
    {
        var overridesBySeries = rows
            .Where(row => row.SeriesId is not null)
            .ToLookup(row => row.SeriesId!.Value);

        return rows
            .Where(row => row.SeriesId is null)
            .Select(row => FromRow(row, overridesBySeries[row.Id]))
            .ToList();
    }

    private static EventRow ToRow(IEvent evt, Guid id, Guid calendarId) => evt switch
    {
        TimedEvent timed => TimedRow(timed, id, calendarId),
        AllDayEvent allDay => AllDayRow(allDay, id, calendarId),
        _ => throw new NotSupportedException($"Events of type '{evt.GetType().Name}' can't be stored.")
    };

    private static EventRow TimedRow(TimedEvent evt, Guid id, Guid calendarId)
    {
        var calendar = evt.StartTime.Calendar;
        var end = evt.EndTime.WithCalendar(calendar);
        return new EventRow
        {
            Id = id,
            CalendarId = calendarId,
            Kind = EventRow.TimedKind,
            Name = evt.Name,
            Description = evt.Description,
            CalendarSystem = NameOf(calendar),
            StartLocal = FormatDateTime(evt.StartTime.LocalDateTime),
            StartOffset = FormatOffset(evt.StartTime.Offset),
            StartZone = evt.StartTime.Zone.Id,
            EndLocal = FormatDateTime(end.LocalDateTime),
            EndOffset = FormatOffset(end.Offset),
            EndZone = end.Zone.Id,
            Recurrence = evt.Recurrence is { } recurrence ? WriteRecurrence(recurrence.Set) : null
        };
    }

    private static EventRow AllDayRow(AllDayEvent evt, Guid id, Guid calendarId)
    {
        var calendar = evt.StartDate.Calendar;
        return new EventRow
        {
            Id = id,
            CalendarId = calendarId,
            Kind = EventRow.AllDayKind,
            Name = evt.Name,
            Description = evt.Description,
            CalendarSystem = NameOf(calendar),
            StartDate = FormatDate(evt.StartDate),
            EndDate = FormatDate(evt.EndDate.WithCalendar(calendar)),
            Recurrence = evt.Recurrence is { } recurrence ? WriteRecurrence(recurrence.Set) : null
        };
    }

    /// <summary>
    /// Returns one row for each override of a recurring event, with the series row as the base.
    /// </summary>
    private static IEnumerable<EventRow> OverrideRows<TEvent>(
        IReadOnlyDictionary<LocalDate, TEvent?> overrides, EventRow seriesRow, ExistingIdFn existingId)
        where TEvent : class, IEvent
    {
        foreach (var (originalDate, overrideEvent) in overrides)
        {
            if (overrideEvent is null)
            {
                var recurrenceId = FormatDate(originalDate.WithCalendar(CalendarOf(seriesRow.CalendarSystem)));
                yield return new EventRow
                {
                    Id = existingId(seriesRow.Id, recurrenceId) ?? Guid.CreateVersion7(),
                    CalendarId = seriesRow.CalendarId,
                    SeriesId = seriesRow.Id,
                    RecurrenceId = recurrenceId,
                    Canceled = true,
                    Kind = seriesRow.Kind,
                    CalendarSystem = seriesRow.CalendarSystem
                };
            }
            else
            {
                var recurrenceId = FormatDate(originalDate.WithCalendar(CalendarSystemOf(overrideEvent)));
                var id = existingId(seriesRow.Id, recurrenceId) ?? overrideEvent.Id;
                yield return ToRow(overrideEvent, id, seriesRow.CalendarId) with
                {
                    SeriesId = seriesRow.Id,
                    RecurrenceId = recurrenceId,
                    Recurrence = null // An override is a single occurrence
                };
            }
        }
    }

    private static CalendarSystem CalendarSystemOf(IEvent evt) => evt switch
    {
        TimedEvent timed => timed.StartTime.Calendar,
        AllDayEvent allDay => allDay.StartDate.Calendar,
        _ => throw new NotSupportedException($"Events of type '{evt.GetType().Name}' can't be stored.")
    };

    private static IEvent FromRow(EventRow row, IEnumerable<EventRow> overrideRows) => row.Kind switch
    {
        EventRow.TimedKind => TimedFromRow(row, overrideRows),
        EventRow.AllDayKind => AllDayFromRow(row, overrideRows),
        _ => throw new FormatException($"Event '{row.Id}' has unknown kind '{row.Kind}'.")
    };

    private static TimedEvent TimedFromRow(EventRow row, IEnumerable<EventRow> overrideRows)
    {
        var evt = SingleTimed(row);
        if (row.Recurrence is not { } lines) return evt;
        var set = RecurrenceLineParser.ParseForTimedEvent(ReadRecurrence(lines), evt.StartTime);
        return evt with { Recurrence = new Recurrence<TimedEvent>(set, Overrides(overrideRows, SingleTimed)) };
    }

    private static AllDayEvent AllDayFromRow(EventRow row, IEnumerable<EventRow> overrideRows)
    {
        var evt = SingleAllDay(row);
        if (row.Recurrence is not { } lines) return evt;
        var set = RecurrenceLineParser.ParseForAllDayEvent(ReadRecurrence(lines));
        return evt with { Recurrence = new Recurrence<AllDayEvent>(set, Overrides(overrideRows, SingleAllDay)) };
    }

    private static Dictionary<LocalDate, TEvent?> Overrides<TEvent>(
        IEnumerable<EventRow> rows, Func<EventRow, TEvent> fromRow)
        where TEvent : class
    {
        var overrides = new Dictionary<LocalDate, TEvent?>();
        foreach (var row in rows)
        {
            var originalDate = ParseDate(Required(row.RecurrenceId, row, "recurrence_id"), CalendarOf(row.CalendarSystem));
            overrides[originalDate] = row.Canceled ? null : fromRow(row);
        }
        return overrides;
    }

    private static TimedEvent SingleTimed(EventRow row)
    {
        if (row.Kind != EventRow.TimedKind)
            throw new FormatException($"Event '{row.Id}' is '{row.Kind}', expected '{EventRow.TimedKind}'.");
        var calendar = CalendarOf(row.CalendarSystem);
        var start = ToZoned(
            ParseDateTime(Required(row.StartLocal, row, "start_local"), calendar),
            ZoneOf(Required(row.StartZone, row, "start_zone")),
            ParseOffset(Required(row.StartOffset, row, "start_offset")));
        var end = ToZoned(
            ParseDateTime(Required(row.EndLocal, row, "end_local"), calendar),
            ZoneOf(Required(row.EndZone, row, "end_zone")),
            ParseOffset(Required(row.EndOffset, row, "end_offset")));
        return new TimedEvent(row.Name ?? string.Empty, row.Description ?? string.Empty, start, end) { Id = row.Id };
    }

    private static AllDayEvent SingleAllDay(EventRow row)
    {
        if (row.Kind != EventRow.AllDayKind)
            throw new FormatException($"Event '{row.Id}' is '{row.Kind}', expected '{EventRow.AllDayKind}'.");
        var calendar = CalendarOf(row.CalendarSystem);
        return new AllDayEvent(
            row.Name ?? string.Empty,
            row.Description ?? string.Empty,
            ParseDate(Required(row.StartDate, row, "start_date"), calendar),
            ParseDate(Required(row.EndDate, row, "end_date"), calendar)) { Id = row.Id };
    }

    private static string WriteRecurrence(RecurrenceSet set) => string.Join('\n', RecurrenceLineWriter.Write(set));

    private static string[] ReadRecurrence(string lines) => lines.Split('\n');

    private static string Required(string? value, EventRow row, string column) =>
        value ?? throw new FormatException($"Event '{row.Id}' has no {column}.");
}
