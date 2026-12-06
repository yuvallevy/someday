using Someday.Core.EventTypes;

namespace Someday.Storage;

internal static class EventRowMapper
{
    public static EventRow ToRow(IEvent evt) => evt switch
    {
        TimedEvent timed => TimedRow(timed),
        AllDayEvent allDay => AllDayRow(allDay),
        _ => throw new NotSupportedException($"Events of type '{evt.GetType().Name}' can't be stored.")
    };

    private static EventRow TimedRow(TimedEvent evt) =>
        new()
        {
            Id = evt.Id,
            Kind = EventRow.TimedKind,
            Name = evt.Name,
            Description = evt.Description
        };

    private static EventRow AllDayRow(AllDayEvent evt) =>
        new()
        {
            Id = evt.Id,
            Kind = EventRow.AllDayKind,
            Name = evt.Name,
            Description = evt.Description
        };
}
