using System.Runtime.CompilerServices;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using NodaTime;
using Someday.Core.EventTypes;

namespace Someday.Sync;

public sealed class GoogleCalendarClient : IDisposable
{
    private const int MaxPageSize = 2500;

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
                var somedayEvent = GoogleEventMapper.MapSingleEvent(googleEvent);
                if (somedayEvent is not null)
                {
                    yield return somedayEvent;
                }
            }
            pageToken = response.NextPageToken;
        } while (pageToken is not null);
    }

    public void Dispose() => service.Dispose();
}
