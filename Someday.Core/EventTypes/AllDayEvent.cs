using NodaTime;

namespace Someday.Core.EventTypes;

public record AllDayEvent(
    string Name,
    string Description,
    LocalDate StartDate,
    LocalDate EndDate
) : IEvent
{
    /// <summary>
    /// Returns the first instant of the start date in UTC.
    /// Used only for sorting; not useful in any context where time zone is relevant.
    /// </summary>
    public Instant StartInstant => StartDate.AtStartOfDayInZone(DateTimeZone.Utc).ToInstant();
}