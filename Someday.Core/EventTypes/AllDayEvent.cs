using NodaTime;
using Someday.Core.Recurrence;

namespace Someday.Core.EventTypes;

public record AllDayEvent(
    string Name,
    string Description,
    LocalDate StartDate,
    LocalDate EndDate
) : IEvent
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>
    /// Returns the first instant of the start date in UTC.
    /// Used only for sorting; not useful in any context where time zone is relevant.
    /// </summary>
    public Instant StartInstant => StartDate.AtStartOfDayInZone(DateTimeZone.Utc).ToInstant();

    /// <summary>
    /// If null, this event is not recurring.
    /// Otherwise, this event is the first occurrence of the series; use RecurrenceExpander to get the rest.
    /// </summary>
    public Recurrence<AllDayEvent>? Recurrence { get; init; }
}
