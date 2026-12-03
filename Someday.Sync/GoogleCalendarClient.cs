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

    // The window around now in which Google expands series Someday can't represent.
    // Days rather than years because an Instant has no calendar; the leap day either way doesn't matter
    // (we don't need the limit to be exactly a whole number of years, we just need it to be there)
    private const int FallbackDaysBack = 365;
    private const int FallbackDaysAhead = 2 * 365;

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
    /// Returns every event in the calendar, unbounded by time.
    /// Recurring events come back as a single event with its Recurrence set,
    /// with edited and canceled occurrences included as overrides, to be expanded by RecurrenceExpander.
    /// </summary>
    /// <remarks>
    /// The whole calendar is fetched so that every edited occurrence arrives alongside its series. With a time range,
    /// Google leaves out occurrences that were moved out of the range, and the series would still show them in their
    /// original slot.
    /// Series Someday can't represent are expanded by Google instead, but only within a fixed window around now,
    /// since such a series may never end. Their occurrences outside that window are not returned.
    /// </remarks>
    public async IAsyncEnumerable<IEvent> FetchCalendarEvents(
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
        var now = SystemClock.Instance.GetCurrentInstant();
        var fallbackFrom = now - Duration.FromDays(FallbackDaysBack);
        var fallbackTo = now + Duration.FromDays(FallbackDaysAhead);
        foreach (var seriesId in result.UnsupportedSeriesIds)
        {
            await foreach (var instance in FetchInstances(calendarId, seriesId, fallbackFrom, fallbackTo, cancellationToken))
                yield return instance;
        }
    }

    /// <summary>
    /// Returns the occurrences of a recurring event in the given range, as expanded by Google, as one-off events.
    /// </summary>
    private async IAsyncEnumerable<IEvent> FetchInstances(
        string calendarId,
        string seriesId,
        Instant fromTime,
        Instant toTime,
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
