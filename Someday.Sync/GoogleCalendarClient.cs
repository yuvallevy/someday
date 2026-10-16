using System.Runtime.CompilerServices;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using NodaTime;
using NodaTime.Text;
using Someday.Core.EventTypes;

namespace Someday.Sync;

public sealed class GoogleCalendarClient : IDisposable
{
    private const int MaxPageSize = 2500;

    private static readonly LocalDatePattern IsoDate = LocalDatePattern.Iso;

    private readonly CalendarService service;

    public GoogleCalendarClient(UserCredential credential)
    {
        service = new CalendarService(new Google.Apis.Services.BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "Someday"
        });
    }

    public async IAsyncEnumerable<IEvent> FetchCalendarEvents(
        ZonedDateTime fromTime,
        ZonedDateTime toTime,
        string calendarId = "primary",
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        string? pageToken = null;
        do // pageToken will be null on the first iteration
        {
            var request = service.Events.List(calendarId);
            request.MaxResults = MaxPageSize;
            request.TimeMinDateTimeOffset = fromTime.ToDateTimeOffset();
            request.TimeMaxDateTimeOffset = toTime.ToDateTimeOffset();
            request.PageToken = pageToken;
            var response = await request.ExecuteAsync(cancellationToken);
            foreach (var googleEvent in response.Items ?? Array.Empty<Event>())
            {
                cancellationToken.ThrowIfCancellationRequested(); 
                var somedayEvent = GoogleEventToSomedayEvent(googleEvent);
                if (somedayEvent is not null)
                {
                    yield return somedayEvent;
                }
            }
            pageToken = response.NextPageToken;
        } while (pageToken is not null);
    }
    
    private static IEvent? GoogleEventToSomedayEvent(Event googleEvent)
    {
        if (googleEvent.Status == "cancelled") return null;
        
        if (googleEvent.Start?.Date is not null)
            return GoogleEventToAllDayEvent(googleEvent);
        
        return GoogleEventToTimedEvent(googleEvent);
    }

    private static TimedEvent? GoogleEventToTimedEvent(Event googleEvent)
    {
        if (googleEvent.Start?.DateTimeDateTimeOffset is not { } startOffset ||
            googleEvent.End?.DateTimeDateTimeOffset is not { } endOffset) return null;

        return new TimedEvent(
            googleEvent.Summary,
            googleEvent.Description,
            Instant.FromDateTimeOffset(startOffset).InZone(ZoneFromIanaId(googleEvent.Start.TimeZone) ?? DateTimeZone.Utc),
            Instant.FromDateTimeOffset(endOffset).InZone(ZoneFromIanaId(googleEvent.End.TimeZone) ?? DateTimeZone.Utc));
    }
    
    private static AllDayEvent GoogleEventToAllDayEvent(Event googleEvent)
    {
        var startDate = IsoDate.Parse(googleEvent.Start.Date).Value;
        var endDate = IsoDate.Parse(googleEvent.End.Date).Value.PlusDays(-1); // Google's end date is exclusive
        return new AllDayEvent(googleEvent.Summary, googleEvent.Description, startDate, endDate);
    }

    private static DateTimeZone? ZoneFromIanaId(string? ianaId) =>
        ianaId is null ? null : DateTimeZoneProviders.Tzdb.GetZoneOrNull(ianaId);

    public void Dispose() => service.Dispose();
}