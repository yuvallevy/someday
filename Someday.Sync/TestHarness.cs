using Someday.Core.EventTypes;

namespace Someday.Sync;

public static class TestHarness
{
    public static async Task Main(string[] args)
    {
        var clientSecretsPath = args.FirstOrDefault() ?? "client_secret.json";

        if (!File.Exists(clientSecretsPath))
        {
            await Console.Error.WriteLineAsync($"No OAuth client file at '{clientSecretsPath}'.");
            return;
        }

        using var auth = await GoogleCalendarAuth.CreateAsync(clientSecretsPath);
        var credential = await auth.TryRestoreAsync() ?? await auth.AuthorizeAsync();
        Console.WriteLine($"Signed in. Tokens cached in {GoogleCalendarAuth.TokenStorePath}");

        var googleCalendarClient = new GoogleCalendarClient(credential);

        await foreach (var (_, _, somedayEvent) in googleCalendarClient.FetchCalendarEvents())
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
}
