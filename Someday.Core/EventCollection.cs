using System.Collections;
using Someday.Core.EventTypes;

namespace Someday.Core;

public class EventCollection(IEnumerable<IEvent> events) : IEnumerable<IEvent>
{
    public IEnumerator<IEvent> GetEnumerator() => events.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}