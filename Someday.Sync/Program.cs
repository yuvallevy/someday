using NodaTime;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using NodaTime.Text;
using Someday.Core.EventTypes;

namespace Someday.Sync;

public static class Program
{
    public static async Task Main(string[] args)
    {
        var clientSecretsPath = args.FirstOrDefault() ?? "client_secret.json";

        if (!File.Exists(clientSecretsPath))
        {
            await Console.Error.WriteLineAsync($"No OAuth client file at '{clientSecretsPath}'.");
            return;
        }

        var credential = await GoogleCalendarAuth.AuthorizeAsync(clientSecretsPath);
        Console.WriteLine($"Signed in. Tokens cached in {GoogleCalendarAuth.TokenStorePath}");

        var service = new CalendarService(new Google.Apis.Services.BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "Someday"
        });

        var fromTime = SystemClock.Instance.GetCurrentInstant().ToDateTimeOffset();
        var toTime = SystemClock.Instance.GetCurrentInstant().Plus(Duration.FromDays(14)).ToDateTimeOffset();

        await foreach (var somedayEvent in FetchCalendarEvents(service, fromTime, toTime))
        {
            if (somedayEvent is TimedEvent timedEvent)
            {
                Console.WriteLine($"{timedEvent.Name} from {timedEvent.StartTime} to {timedEvent.EndTime}");
            }
            else if (somedayEvent is AllDayEvent allDayEvent)
            {
                Console.WriteLine($"{allDayEvent.Name} from {allDayEvent.StartDate} to {allDayEvent.EndDate}");
            }
        }
    }

    private static async IAsyncEnumerable<IEvent> FetchCalendarEvents(CalendarService service, DateTimeOffset fromTime, DateTimeOffset toTime)
    {
        string? pageToken = null;
        do // pageToken will be null on the first iteration
        {
            var request = service.Events.List("primary");
            request.MaxResults = 10;
            request.TimeMinDateTimeOffset = fromTime;
            request.TimeMaxDateTimeOffset = toTime;
            request.PageToken = pageToken;
            var response = await request.ExecuteAsync();
            foreach (var googleEvent in response.Items ?? Array.Empty<Event>())
            {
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
            Instant.FromDateTimeOffset(startOffset).InZone(ResolveZone(googleEvent.Start.TimeZone) ?? DateTimeZone.Utc),
            Instant.FromDateTimeOffset(endOffset).InZone(ResolveZone(googleEvent.End.TimeZone) ?? DateTimeZone.Utc));
    }
    
    private static AllDayEvent GoogleEventToAllDayEvent(Event googleEvent)
    {
        var startDate = LocalDatePattern.Iso.Parse(googleEvent.Start.Date).Value;
        var endDate = LocalDatePattern.Iso.Parse(googleEvent.End.Date).Value.PlusDays(-1); // Google's end date is exclusive
        return new AllDayEvent(googleEvent.Summary, googleEvent.Description, startDate, endDate);
    }

    private static DateTimeZone? ResolveZone(string? ianaId) =>
        ianaId is null ? null : DateTimeZoneProviders.Tzdb.GetZoneOrNull(ianaId);
}
