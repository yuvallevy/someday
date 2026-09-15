using NodaTime;

namespace Someday.Core.EventTypes;

public record TimedEvent(
    string Name,
    string Description,
    ZonedDateTime StartTime,
    ZonedDateTime EndTime
) : IEvent
{
    public Instant StartInstant => StartTime.ToInstant();
}