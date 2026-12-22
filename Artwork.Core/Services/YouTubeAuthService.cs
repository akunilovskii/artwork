using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Artwork.Core.Configuration;

namespace Artwork.Core.Services;

public interface IYouTubeAuthService
{
    Task<string> AcquireRefreshTokenAsync(CancellationToken cancellationToken = default);
}

public sealed class YouTubeAuthService(HttpClient httpClient, AppSettings settings) : IYouTubeAuthService
{
    public async Task<string> AcquireRefreshTokenAsync(CancellationToken cancellationToken = default)
    {
        using var listener = StartCallbackListener(settings.YouTubeRedirectUri);
        var redirectUri = listener.Prefixes.Single();
        var state = Guid.NewGuid().ToString("N");
        var codeVerifier = CreateCodeVerifier();
        var codeChallenge = Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier)));
        var scope = string.Join(" ", settings.YouTubeScopes);
        var authorizeUrl = "https://accounts.google.com/o/oauth2/v2/auth" +
                           $"?client_id={Uri.EscapeDataString(settings.YouTubeClientId)}" +
                           $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
                           "&response_type=code" +
                           $"&scope={Uri.EscapeDataString(scope)}" +
                           "&access_type=offline&prompt=consent&include_granted_scopes=true" +
                           $"&state={state}" +
                           $"&code_challenge={Uri.EscapeDataString(codeChallenge)}" +
                           "&code_challenge_method=S256";

        OpenBrowser(authorizeUrl);
        var callback = await WaitForAuthCallbackAsync(listener, TimeSpan.FromMinutes(5), cancellationToken);

        if (!string.IsNullOrWhiteSpace(callback.Error))
        {
            throw new InvalidOperationException($"Google authorization failed: {callback.Error}.");
        }

        if (string.IsNullOrWhiteSpace(callback.Code))
        {
            throw new InvalidOperationException("Google authorization did not return an authorization code.");
        }

        if (!string.Equals(state, callback.State, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Google authorization returned an invalid state value.");
        }

        using var response = await httpClient.PostAsync(
            "https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = settings.YouTubeClientId,
                ["client_secret"] = settings.YouTubeClientSecret,
                ["code"] = callback.Code,
                ["code_verifier"] = codeVerifier,
                ["grant_type"] = "authorization_code",
                ["redirect_uri"] = redirectUri
            }),
            cancellationToken);

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Google token exchange failed: {ReadError(content, response.ReasonPhrase)}");
        }

        using var document = JsonDocument.Parse(content);
        if (!document.RootElement.TryGetProperty("refresh_token", out var tokenElement) ||
            string.IsNullOrWhiteSpace(tokenElement.GetString()))
        {
            throw new InvalidOperationException(
                "Google did not return a refresh token. Remove the app from your Google account permissions and authorize again.");
        }

        return tokenElement.GetString()!;
    }

    internal static HttpListener StartCallbackListener(string redirectUri)
    {
        var uri = new Uri(redirectUri);
        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
            !IPAddress.TryParse(uri.Host, out var address) ||
            !IPAddress.IsLoopback(address))
        {
            throw new InvalidOperationException("The YouTube redirect URI must use an HTTP loopback address such as http://127.0.0.1:54321/.");
        }

        // Reserve the callback before opening Google. Another app may own the preferred port.
        for (int attempt = 0; ; attempt++)
        {
            var port = uri.Port;
            if (attempt > 0)
            {
                using var probe = new TcpListener(address, 0);
                probe.Start();
                port = ((IPEndPoint)probe.LocalEndpoint).Port;
            }

            var listener = new HttpListener();
            try
            {
                listener.Prefixes.Add($"http://{uri.Host}:{port}{uri.AbsolutePath.TrimEnd('/')}/");
                listener.Start();
                return listener;
            }
            catch (HttpListenerException ex) when (attempt < 4 && ex.NativeErrorCode is 32 or 183 or 10048 or 5)
            {
                listener.Close();
            }
            catch
            {
                listener.Close();
                throw;
            }
        }
    }

    private static async Task<AuthCallback> WaitForAuthCallbackAsync(
        HttpListener listener, TimeSpan timeout, CancellationToken cancellationToken)
    {

        using var timeoutCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCancellation.CancelAfter(timeout);
        var context = await listener.GetContextAsync().WaitAsync(timeoutCancellation.Token);
        var request = context.Request;
        var callback = new AuthCallback(
            request.QueryString["code"] ?? string.Empty,
            request.QueryString["state"] ?? string.Empty,
            request.QueryString["error"] ?? string.Empty);

        const string responseHtml = "<html><body><h2>Return to Artwork</h2><p>Check the sign-in result in Artwork. You can close this tab.</p></body></html>";
        var buffer = Encoding.UTF8.GetBytes(responseHtml);
        context.Response.ContentLength64 = buffer.Length;
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.OutputStream.WriteAsync(buffer, timeoutCancellation.Token);
        context.Response.Close();
        return callback;
    }

    private static string CreateCodeVerifier() => Base64UrlEncode(RandomNumberGenerator.GetBytes(64));

    private static string Base64UrlEncode(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string ReadError(string content, string? fallback)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            var error = root.TryGetProperty("error_description", out var description)
                ? description.GetString()
                : root.TryGetProperty("error", out var value) ? value.GetString() : null;
            return string.IsNullOrWhiteSpace(error) ? fallback ?? "Unknown error" : error;
        }
        catch (JsonException)
        {
            return fallback ?? "Unknown error";
        }
    }

    private static void OpenBrowser(string url)
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    private sealed record AuthCallback(string Code, string State, string Error);
}
