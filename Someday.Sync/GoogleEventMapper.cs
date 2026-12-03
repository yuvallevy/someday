using Google.Apis.Calendar.v3.Data;
using NodaTime;
using NodaTime.Text;
using Someday.Core.EventTypes;

namespace Someday.Sync;

/// <summary>
/// Converts Google Calendar events, as returned by Events.List with singleEvents=false, into Someday events.
/// </summary>
internal static class GoogleEventMapper
{
    // Canceled events have this status - this is how Google Calendar indicates them
    private const string Canceled = "cancelled";

    private static readonly LocalDatePattern IsoDate = LocalDatePattern.Iso;

    public static IEvent? MapSingleEvent(Event googleEvent) =>
        googleEvent.Status switch
        {
            Canceled => null,
            _ => googleEvent.Start?.Date is not null ? ToAllDayEvent(googleEvent) : ToTimedEvent(googleEvent)
        };

    private static TimedEvent? ToTimedEvent(Event googleEvent)
    {
        if (googleEvent.Start?.DateTimeDateTimeOffset is not { } startOffset ||
            googleEvent.End?.DateTimeDateTimeOffset is not { } endOffset) return null;

        return new TimedEvent(
            googleEvent.Summary,
            googleEvent.Description,
            Instant.FromDateTimeOffset(startOffset).InZone(ZoneFromIanaId(googleEvent.Start.TimeZone) ?? DateTimeZone.Utc),
            Instant.FromDateTimeOffset(endOffset).InZone(ZoneFromIanaId(googleEvent.End.TimeZone) ?? DateTimeZone.Utc));
    }

    private static AllDayEvent ToAllDayEvent(Event googleEvent)
    {
        var startDate = IsoDate.Parse(googleEvent.Start.Date).Value;
        var endDate = IsoDate.Parse(googleEvent.End.Date).Value.PlusDays(-1); // Google's end date is exclusive
        return new AllDayEvent(googleEvent.Summary, googleEvent.Description, startDate, endDate);
    }

    private static DateTimeZone? ZoneFromIanaId(string? ianaId) =>
        ianaId is null ? null : DateTimeZoneProviders.Tzdb.GetZoneOrNull(ianaId);
}
