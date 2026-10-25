using System.Collections;
using NodaTime;
using Someday.Core.EventTypes;
using Someday.Core.Recurrence;

namespace Someday.Core;

public class EventCollection(IEnumerable<IEvent> events) : IEnumerable<IEvent>
{
    public IEnumerator<IEvent> GetEnumerator() => events.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Returns every event that might be visible between the given dates, with recurring events expanded into their
    /// individual occurrences. Callers still need to filter by exact date, since time zones can shift events by a day.
    /// </summary>
    public IEnumerable<IEvent> OccurrencesBetween(LocalDate startDateInclusive, LocalDate endDateInclusive) =>
        events.SelectMany(evt => RecurrenceExpander.Expand(evt, startDateInclusive, endDateInclusive));
}
