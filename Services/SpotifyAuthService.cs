using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Artwork.Configuration;

namespace Artwork.Services;

public interface ISpotifyAuthService
{
    Task<string> AcquireRefreshTokenAsync();
}

public class SpotifyAuthService : ISpotifyAuthService
{
    private readonly HttpClient _http;
    private readonly AppSettings _settings;

    public SpotifyAuthService(HttpClient http, AppSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public async Task<string> AcquireRefreshTokenAsync()
    {
        var state = Guid.NewGuid().ToString("N");
        var scope = string.Join(" ", _settings.SpotifyScopes);
        var authorizeUrl = $"https://accounts.spotify.com/authorize?response_type=code&client_id={Uri.EscapeDataString(_settings.SpotifyClientId)}&scope={Uri.EscapeDataString(scope)}&redirect_uri={Uri.EscapeDataString(_settings.SpotifyRedirectUri)}&state={state}";

        Console.WriteLine("Opening browser for Spotify authorization...");
        OpenBrowser(authorizeUrl);

        var (code, returnedState) = await WaitForAuthCallbackAsync(_settings.SpotifyRedirectUri, TimeSpan.FromMinutes(5));
        if (string.IsNullOrEmpty(code))
            throw new InvalidOperationException("Authorization failed or canceled.");
        if (!string.Equals(state, returnedState, StringComparison.Ordinal))
            throw new InvalidOperationException("State mismatch.");

        var tokenEndpoint = "https://accounts.spotify.com/api/token";
        using var req = new HttpRequestMessage(HttpMethod.Post, tokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = _settings.SpotifyRedirectUri
            })
        };
        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_settings.SpotifyClientId}:{_settings.SpotifyClientSecret}"));
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);

        var resp = await _http.SendAsync(req);
        var content = await resp.Content.ReadAsStringAsync();
        resp.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        var refreshToken = root.GetProperty("refresh_token").GetString();
        if (string.IsNullOrEmpty(refreshToken))
            throw new InvalidOperationException("No refresh token returned. Ensure 'playlist-modify-private' scope and Authorization Code flow.");

        return refreshToken;
    }

    private static async Task<(string code, string state)> WaitForAuthCallbackAsync(string redirectUri, TimeSpan timeout)
    {
        var uri = new Uri(redirectUri);
        var prefix = $"http://{uri.Host}:{uri.Port}{uri.AbsolutePath.TrimEnd('/')}/";
        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();

        using var cts = new CancellationTokenSource(timeout);
        var ctxTask = listener.GetContextAsync();
        using var reg = cts.Token.Register(() => ((IAsyncResult)ctxTask).AsyncWaitHandle.Close());

        var ctx = await ctxTask;
        var request = ctx.Request;
        var code = request.QueryString["code"] ?? string.Empty;
        var state = request.QueryString["state"] ?? string.Empty;

        var responseHtml = "<html><body>You can close this window and return to the app.</body></html>";
        var buffer = Encoding.UTF8.GetBytes(responseHtml);
        ctx.Response.ContentLength64 = buffer.Length;
        ctx.Response.ContentType = "text/html; charset=utf-8";
        await ctx.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        ctx.Response.OutputStream.Close();
        listener.Stop();

        return (code, state);
    }

    private static void OpenBrowser(string url)
    {
        try
        {
            using var p = new System.Diagnostics.Process();
            p.StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            };
            p.Start();
        }
        catch
        {
            Console.WriteLine($"Open this URL manually to authorize: {url}");
        }
    }
}
