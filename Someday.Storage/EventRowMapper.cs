using System.Globalization;
using NodaTime;
using NodaTime.Text;
using Someday.Core;
using Someday.Core.EventTypes;
using Someday.Core.Recurrence;

namespace Someday.Storage;

internal static class EventRowMapper
{
    private static readonly LocalTimePattern TimePattern =
        LocalTimePattern.CreateWithInvariantCulture("HH':'mm':'ss.FFFFFFFFF");

    private static readonly OffsetPattern OffsetPattern = OffsetPattern.GeneralInvariant;

    /// <summary>
    /// Converts an event to a set of rows representing itself and its overrides, if any.
    /// </summary>
    public static IEnumerable<EventRow> ToRows(RemoteEvent remote)
    {
        var seriesRow = ToRow(remote.Event) with { RemoteId = remote.RemoteId, ETag = remote.ETag };
        IEnumerable<EventRow> overrideRows = remote.Event switch
        {
            // If the event is recurring, derive rows for its overrides
            TimedEvent { Recurrence: { } recurrence } => OverrideRows(recurrence.Overrides, seriesRow),
            AllDayEvent { Recurrence: { } recurrence } => OverrideRows(recurrence.Overrides, seriesRow),
            // If the event is not recurring, there are no overrides to worry about, just the event itself
            _ => []
        };
        return [seriesRow, .. overrideRows];
    }

    private static EventRow ToRow(IEvent evt) => evt switch
    {
        TimedEvent timed => TimedRow(timed),
        AllDayEvent allDay => AllDayRow(allDay),
        _ => throw new NotSupportedException($"Events of type '{evt.GetType().Name}' can't be stored.")
    };

    private static EventRow TimedRow(TimedEvent evt)
    {
        var calendar = evt.StartTime.Calendar;
        var end = evt.EndTime.WithCalendar(calendar);
        return new EventRow
        {
            Id = evt.Id,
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

    private static EventRow AllDayRow(AllDayEvent evt)
    {
        var calendar = evt.StartDate.Calendar;
        return new EventRow
        {
            Id = evt.Id,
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
        IReadOnlyDictionary<LocalDate, TEvent?> overrides, EventRow seriesRow)
        where TEvent : class, IEvent
    {
        foreach (var (originalDate, overrideEvent) in overrides)
        {
            if (overrideEvent is null)
            {
                var recurrenceId = FormatDate(originalDate.WithCalendar(CalendarOf(seriesRow.CalendarSystem)));
                yield return new EventRow
                {
                    Id = Guid.CreateVersion7(),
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
                yield return ToRow(overrideEvent) with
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

    private static string NameOf(CalendarSystem calendar)
    {
        var name = RScale.NameOf(calendar);
        if (name != "GREGORIAN" && RScale.CalendarOf(name) != calendar)
            throw new NotSupportedException($"Calendar system '{calendar.Id}' can't be stored: '{name}' reads back as '{RScale.CalendarOf(name).Id}'.");
        return name;
    }

    private static CalendarSystem CalendarOf(string name) =>
        name == "GREGORIAN" ? CalendarSystem.Iso : RScale.CalendarOf(name);

    private static string FormatDate(LocalDate date)
    {
        if (date.Year < 1) throw new NotSupportedException($"Year {date.Year} can't be stored.");
        var month = RScale.MonthOf(date);
        return string.Create(CultureInfo.InvariantCulture, $"{date.Year:D4}-{month.Number:D2}{(month.IsLeap ? "L" : "")}-{date.Day:D2}");
    }

    private static LocalDate ParseDate(string text, CalendarSystem calendar)
    {
        var parts = text.Split('-');
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ||
            !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day))
            throw new FormatException($"Malformed date '{text}'.");

        var month = RScaleMonth.Parse(parts[1]);
        var monthIndex = RScale.MonthIndex(calendar, year, month)
                         ?? throw new FormatException($"Month {month} does not occur in year {year} of '{calendar.Id}'.");
        if (day < 1 || day > calendar.GetDaysInMonth(year, monthIndex))
            throw new FormatException($"Day {day} does not occur in month {month} of year {year} of '{calendar.Id}'.");
        return new LocalDate(year, monthIndex, day, calendar);
    }

    private static string FormatDateTime(LocalDateTime dateTime) =>
        FormatDate(dateTime.Date) + "T" + TimePattern.Format(dateTime.TimeOfDay);

    private static LocalDateTime ParseDateTime(string text, CalendarSystem calendar)
    {
        var separator = text.IndexOf('T');
        if (separator < 0) throw new FormatException($"Malformed date-time '{text}'.");
        return ParseDate(text[..separator], calendar) + TimePattern.Parse(text[(separator + 1)..]).GetValueOrThrow();
    }

    private static string FormatOffset(Offset offset) => OffsetPattern.Format(offset);
}
