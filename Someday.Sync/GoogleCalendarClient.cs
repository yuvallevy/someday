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

    /// <summary>
    /// Returns the events that overlap the given range.
    /// Recurring events come back as a single event with its Recurrence set,
    /// with edited and canceled occurrences included as overrides, to be expanded by RecurrenceExpander.
    /// </summary>
    /// <remarks>
    /// Google does not return occurrences that have been moved out of the requested range,
    /// so its series still produces it in its original slot.
    /// Fetching the whole calendar would avoid this, at the cost of a slower first load.
    /// TODO: this needs to be done anyway - saving that for later
    /// </remarks>
    public async IAsyncEnumerable<IEvent> FetchCalendarEvents(
        ZonedDateTime fromTime,
        ZonedDateTime toTime,
        string calendarId = "primary",
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Series and their edited instances can be on different pages, so all pages are needed before mapping.
        var googleEvents = new List<Event>();
        string? pageToken = null;
        do // pageToken will be null on the first iteration
        {
            var request = service.Events.List(calendarId);
            request.MaxResults = MaxPageSize;
            request.TimeMinDateTimeOffset = fromTime.ToDateTimeOffset();
            request.TimeMaxDateTimeOffset = toTime.ToDateTimeOffset();
            request.SingleEvents = false; // Get series, not occurrences
            request.PageToken = pageToken;
            var response = await request.ExecuteAsync(cancellationToken);
            googleEvents.AddRange(response.Items ?? []);
            pageToken = response.NextPageToken;
        } while (pageToken is not null);

        var result = GoogleEventMapper.Map(googleEvents);
        foreach (var somedayEvent in result.Events)
            yield return somedayEvent;

        // Fall back to Google's own expansion for series whose recurrence Someday can't represent.
        foreach (var seriesId in result.UnsupportedSeriesIds)
        {
            await foreach (var instance in FetchInstances(calendarId, seriesId, fromTime, toTime, cancellationToken))
                yield return instance;
        }
    }

    /// <summary>
    /// Returns the occurrences of a recurring event in the given range, as expanded by Google, as one-off events.
    /// </summary>
    private async IAsyncEnumerable<IEvent> FetchInstances(
        string calendarId,
        string seriesId,
        ZonedDateTime fromTime,
        ZonedDateTime toTime,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? pageToken = null;
        do
        {
            var request = service.Events.Instances(calendarId, seriesId);
            request.MaxResults = MaxPageSize;
            request.TimeMinDateTimeOffset = fromTime.ToDateTimeOffset();
            request.TimeMaxDateTimeOffset = toTime.ToDateTimeOffset();
            request.PageToken = pageToken;
            var response = await request.ExecuteAsync(cancellationToken);
            foreach (var instance in response.Items ?? [])
            {
                if (GoogleEventMapper.MapSingleEvent(instance) is { } somedayEvent) yield return somedayEvent;
            }
            pageToken = response.NextPageToken;
        } while (pageToken is not null);
    }

    public void Dispose() => service.Dispose();
}
