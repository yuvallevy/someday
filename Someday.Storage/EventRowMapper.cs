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

    private static string WriteRecurrence(RecurrenceSet set) => string.Join('\n', RecurrenceLineWriter.Write(set));
}
