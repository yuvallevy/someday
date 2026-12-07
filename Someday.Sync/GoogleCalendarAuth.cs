using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Calendar.v3;
using Google.Apis.Util.Store;

namespace Someday.Sync;

public sealed class GoogleCalendarAuth : IDisposable
{
    // Read only for now - we will expand later
    private static readonly string[] Scopes = [CalendarService.Scope.CalendarReadonly];

    public static string TokenStorePath { get; } = Path.Combine(
        // Store tokens outside the build output directory
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Someday",
        "GoogleTokens");

    private readonly GoogleAuthorizationCodeFlow _flow;
    private readonly string _userId;

    /// <summary>
    /// Entry point for setting up authentication against the Google Calendar API.
    /// </summary>
    public static async Task<GoogleCalendarAuth> CreateAsync(
        string clientSecretsPath,
        string userId = "default",
        CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(clientSecretsPath);
        var secrets = (await GoogleClientSecrets.FromStreamAsync(stream, cancellationToken)).Secrets;
        return new GoogleCalendarAuth(secrets, userId);
    }

    private GoogleCalendarAuth(ClientSecrets secrets, string userId)
    {
        _userId = userId;
        _flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = secrets,
            Scopes = Scopes,
            DataStore = new FileDataStore(TokenStorePath, fullPath: true)
        });
    }

    /// <summary>
    /// Returns a credential built from the cached refresh token, or null if there is none.
    /// This method is not interactive, so it can be called at any time to check whether the user is already signed in.
    /// </summary>
    public async Task<UserCredential?> TryRestoreAsync(CancellationToken cancellationToken = default)
    {
        var token = await _flow.LoadTokenAsync(_userId, cancellationToken);

        // An access token with no refresh token can't be renewed once it expires, so for our purposes it's unusable
        return token?.RefreshToken is null ? null : new UserCredential(_flow, _userId, token);
    }

    /// <summary>
    /// Signs the user in interactively through a browser window.
    /// Call this only when the user asks to connect.
    /// </summary>
    public async Task<UserCredential> AuthorizeAsync(CancellationToken cancellationToken = default)
    {
        var installedApp = new AuthorizationCodeInstalledApp(_flow, new LocalServerCodeReceiver());
        return await installedApp.AuthorizeAsync(_userId, cancellationToken);
    }

    /// <summary>
    /// Asks Google to invalidate the refresh token, then forgets it locally.
    /// </summary>
    public async Task SignOutAsync(UserCredential credential, CancellationToken cancellationToken = default)
    {
        await credential.RevokeTokenAsync(cancellationToken);
        await _flow.DeleteTokenAsync(_userId, cancellationToken);
    }

    public void Dispose() => _flow.Dispose();
}
