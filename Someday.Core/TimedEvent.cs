using NodaTime;

namespace Someday.Core;

public record TimedEvent(
    string Name,
    string Description,
    ZonedDateTime StartTime,
    ZonedDateTime EndTime
)
{
    public Instant StartInstant => StartTime.ToInstant();
}