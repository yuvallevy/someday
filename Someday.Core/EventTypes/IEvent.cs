namespace Someday.Core.EventTypes;

public interface IEvent
{
    string Name { get; }
    string Description { get; }
}