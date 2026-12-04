using NodaTime;
using Someday.Core.Recurrence;

namespace Someday.Core.EventTypes;

public record TimedEvent(
    string Name,
    string Description,
    ZonedDateTime StartTime,
    ZonedDateTime EndTime
) : IEvent
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Instant StartInstant => StartTime.ToInstant();

    /// <summary>
    /// If null, this event is not recurring.
    /// Otherwise, this event is the first occurrence of the series; use RecurrenceExpander to get the rest.
    /// </summary>
    public Recurrence<TimedEvent>? Recurrence { get; init; }
}
