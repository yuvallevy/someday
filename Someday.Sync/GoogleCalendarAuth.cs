using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Util.Store;

namespace Someday.Sync;

public static class GoogleCalendarAuth
{
    // Read only for now - we will expand later
    private static readonly string[] Scopes = [CalendarService.Scope.CalendarReadonly];

    public static string TokenStorePath { get; } = Path.Combine(
        // Store tokens outside the build output directory
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Someday",
        "GoogleTokens");

    /// <summary>
    /// Returns a UserCredential for Google Calendar API calls, opening a browser window for authorization if necessary.
    /// </summary>
    public static async Task<UserCredential> AuthorizeAsync(
        string clientSecretsPath,
        string userId = "default",
        CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(clientSecretsPath);
        var secrets = (await GoogleClientSecrets.FromStreamAsync(stream, cancellationToken)).Secrets;

        return await GoogleWebAuthorizationBroker.AuthorizeAsync(
            secrets,
            Scopes,
            userId,
            cancellationToken,
            new FileDataStore(TokenStorePath, fullPath: true));
    }

    public static async Task SignOutAsync(UserCredential credential, CancellationToken cancellationToken = default)
    {
        await credential.RevokeTokenAsync(cancellationToken);
        await credential.Flow.DeleteTokenAsync(credential.UserId, cancellationToken);
    }
}
