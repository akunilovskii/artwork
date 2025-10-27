using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Artwork.Services;

public interface ISpotifyService
{
    Task AddTracksToPlaylistAsync(IEnumerable<(string artist, string title)> tracks);
    Task AddUrisToPlaylistAsync(IEnumerable<string> uris, Action<int, int>? onBatchProgress = null);
    Task<HashSet<string>> GetPlaylistTrackUrisAsync();
    Task<string?> FindTrackUriAsync(string artist, string title);
    Task<(string? uri, string name, string artist)?> FindTrackAsync(string artist, string title);
    Task<List<(string id, string name)>> GetUserPlaylistsAsync();
}

public class SpotifyService : ISpotifyService
{
    private readonly HttpClient _http;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _refreshToken;
    private readonly string _playlistId;

    private string? _accessToken;
    private DateTime _accessTokenExpiresAt;

    public SpotifyService(HttpClient httpClient,
        string clientId,
        string clientSecret,
        string refreshToken,
        string playlistId)
    {
        _http = httpClient;
        _clientId = clientId;
        _clientSecret = clientSecret;
        _refreshToken = refreshToken;
        _playlistId = playlistId;
    }

    public async Task AddTracksToPlaylistAsync(IEnumerable<(string artist, string title)> tracks)
    {
        var trackUris = new List<string>();
        foreach (var (artist, title) in tracks)
        {
            var uri = await FindTrackUriAsync(artist, title);
            if (!string.IsNullOrEmpty(uri))
                trackUris.Add(uri);
        }
        await AddUrisToPlaylistAsync(trackUris);
    }

    public async Task AddUrisToPlaylistAsync(IEnumerable<string> uris, Action<int, int>? onBatchProgress = null)
    {
        var list = uris.Distinct().ToList();
        if (list.Count == 0) return;

        var total = list.Count;
        var index = 0;
        foreach (var chunk in Chunk(list, 100))
        {
            await EnsureAccessTokenAsync();
            var url = $"https://api.spotify.com/v1/playlists/{_playlistId}/tracks";
            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(new { uris = chunk }), Encoding.UTF8, "application/json")
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
            var resp = await _http.SendAsync(req);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Failed to add tracks: {(int)resp.StatusCode} {resp.ReasonPhrase} - {body}");
            }
            index += chunk.Count;
            onBatchProgress?.Invoke(index, total);
        }
    }

    public async Task<HashSet<string>> GetPlaylistTrackUrisAsync()
    {
        await EnsureAccessTokenAsync();
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var url = $"https://api.spotify.com/v1/playlists/{_playlistId}/tracks?fields=items(track(uri)),next&limit=100";
        while (!string.IsNullOrEmpty(url))
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
            var resp = await _http.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            var root = doc.RootElement;
            if (root.TryGetProperty("items", out var items))
            {
                foreach (var item in items.EnumerateArray())
                {
                    if (item.TryGetProperty("track", out var track) && track.TryGetProperty("uri", out var uriProp))
                    {
                        var uri = uriProp.GetString();
                        if (!string.IsNullOrEmpty(uri)) set.Add(uri);
                    }
                }
            }
            url = root.TryGetProperty("next", out var next) && next.ValueKind == JsonValueKind.String ? next.GetString() : null;
        }
        return set;
    }

    public async Task<string?> FindTrackUriAsync(string artist, string title)
    {
        var result = await FindTrackAsync(artist, title);
        return result?.uri;
    }

    public async Task<(string? uri, string name, string artist)?> FindTrackAsync(string artist, string title)
    {
        await EnsureAccessTokenAsync();
        var query = Uri.EscapeDataString($"track:{title} artist:{artist}");
        var url = $"https://api.spotify.com/v1/search?type=track&limit=5&q={query}";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        var resp = await _http.SendAsync(req);
      if (!resp.IsSuccessStatusCode)
            return null;
        using var stream = await resp.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        if (!doc.RootElement.TryGetProperty("tracks", out var tracks) ||
       !tracks.TryGetProperty("items", out var items))
 return null;

        foreach (var item in items.EnumerateArray())
  {
            var name = item.GetProperty("name").GetString() ?? string.Empty;
var artists = item.GetProperty("artists").EnumerateArray().Select(a => a.GetProperty("name").GetString() ?? string.Empty);
        var artistsJoined = string.Join(" ", artists);
         if (IsLooseMatch(artist, artistsJoined) && IsLooseMatch(title, name))
        {
     var uri = item.GetProperty("uri").GetString();
          return (uri, name, artistsJoined);
   }
        }

        // fallback to first item
        var first = items.EnumerateArray().FirstOrDefault();
     if (first.ValueKind != JsonValueKind.Undefined)
        {
    var name = first.GetProperty("name").GetString() ?? string.Empty;
            var artists = first.GetProperty("artists").EnumerateArray().Select(a => a.GetProperty("name").GetString() ?? string.Empty);
 var uri = first.TryGetProperty("uri", out var u) ? u.GetString() : null;
            return (uri, name, string.Join(" ", artists));
        }
   return null;
    }

    public async Task<List<(string id, string name)>> GetUserPlaylistsAsync()
    {
   await EnsureAccessTokenAsync();
        var playlists = new List<(string id, string name)>();
      var url = "https://api.spotify.com/v1/me/playlists?limit=50";
      
        while (!string.IsNullOrEmpty(url))
  {
    using var req = new HttpRequestMessage(HttpMethod.Get, url);
    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        var resp = await _http.SendAsync(req);
        resp.EnsureSuccessStatusCode();
         
            using var stream = await resp.Content.ReadAsStreamAsync();
         using var doc = await JsonDocument.ParseAsync(stream);
            var root = doc.RootElement;
            
  if (root.TryGetProperty("items", out var items))
          {
      foreach (var item in items.EnumerateArray())
  {
         var id = item.GetProperty("id").GetString();
        var name = item.GetProperty("name").GetString();
           if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name))
              {
      playlists.Add((id, name));
    }
   }
  }
        
    url = root.TryGetProperty("next", out var next) && next.ValueKind == JsonValueKind.String 
 ? next.GetString() 
        : null;
        }
        
        return playlists;
    }

    private static bool IsLooseMatch(string expected, string actual)
    {
        static string N(string s) => new string((s ?? string.Empty).ToLowerInvariant().Where(c => char.IsLetterOrDigit(c)).ToArray());
        var e = N(expected);
        var a = N(actual);
        return a.Contains(e) || e.Contains(a);
    }

    private async Task EnsureAccessTokenAsync()
    {
        if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _accessTokenExpiresAt)
            return;

        var tokenEndpoint = "https://accounts.spotify.com/api/token";
        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_clientId}:{_clientSecret}"));
        using var req = new HttpRequestMessage(HttpMethod.Post, tokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = _refreshToken
            })
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
        var resp = await _http.SendAsync(req);
        resp.EnsureSuccessStatusCode();
        using var stream = await resp.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        _accessToken = doc.RootElement.GetProperty("access_token").GetString();
        var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var ei) ? ei.GetInt32() : 3600;
        _accessTokenExpiresAt = DateTime.UtcNow.AddSeconds(expiresIn - 60);
    }

    private static IEnumerable<List<T>> Chunk<T>(IEnumerable<T> source, int size)
    {
        var list = new List<T>(size);
        foreach (var item in source)
        {
            list.Add(item);
            if (list.Count == size)
            {
                yield return list;
                list = new List<T>(size);
            }
        }
        if (list.Count > 0)
            yield return list;
    }
}
