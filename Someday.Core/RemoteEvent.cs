using Someday.Core.EventTypes;

namespace Someday.Core;

/// <summary>
/// An event as received from a calendar provider, with the provider's own id and version for it.
/// Separate from IEvent to prevent coupling with remote providers.
/// </summary>
/// <param name="RemoteId">The provider's id for the event, unique within its calendar.</param>
/// <param name="ETag">The provider's version of the event, if it has one; used to detect conflicting edits.</param>
/// <param name="Event">The event in Someday's model.</param>
public sealed record RemoteEvent(string RemoteId, string? ETag, IEvent Event);
