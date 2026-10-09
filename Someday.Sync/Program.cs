using NodaTime;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;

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

        await foreach (var googleEvent in FetchCalendarEvents(service, fromTime, toTime))
        {
            var start = googleEvent.Start.DateTimeDateTimeOffset;
            var end = googleEvent.End.DateTimeDateTimeOffset;
            Console.WriteLine($"- {googleEvent.Summary} ({start} - {end})");
        }
    }

    private static async IAsyncEnumerable<Event> FetchCalendarEvents(CalendarService service, DateTimeOffset fromTime, DateTimeOffset toTime)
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
            foreach (var item in response.Items ?? Array.Empty<Event>())
            {
                yield return item;
            }
            pageToken = response.NextPageToken;
        } while (pageToken is not null);
    }
}
