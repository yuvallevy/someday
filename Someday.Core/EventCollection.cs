using System.Collections;

namespace Someday.Core;

public class EventCollection(IEnumerable<TimedEvent> events) : IEnumerable<TimedEvent>
{
    public IEnumerator<TimedEvent> GetEnumerator() => events.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}