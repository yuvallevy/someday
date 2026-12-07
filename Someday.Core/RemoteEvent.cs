using Someday.Core.EventTypes;

namespace Someday.Core;

/// <summary>
/// An event as received from a calendar provider, with the provider's own id and version for it.
/// Separate from IEvent to prevent coupling with remote providers.
/// </summary>
public sealed record RemoteEvent(string RemoteId, string? ETag, IEvent Event);
