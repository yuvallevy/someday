namespace Someday.Core.EventTypes;

public interface IEvent
{
    Guid Id { get; }  // Someday-internal ID independent of external providers
    string Name { get; }
    string Description { get; }
}
