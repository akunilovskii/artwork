using AnyAscii;
using Artwork.Core.Configuration;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Artwork.Services;

public interface ISpotifyService
{
    Task AddTracksToPlaylistAsync(IEnumerable<(string artist, string title)> tracks);
    Task AddUrisToPlaylistAsync(IEnumerable<string> uris, Action<int, int>? onBatchProgress = null);
    Task<HashSet<string>> GetPlaylistTrackUrisAsync();
    // Provide a default implementation so adding this method doesn't create an abstract-only change
    Task<List<(string uri, string name, string artist)>> GetPlaylistTracksAsync()
    {
        return Task.FromResult(new List<(string uri, string name, string artist)>());
    }
    Task<string?> FindTrackUriAsync(string artist, string title);
    Task<(string? uri, string name, string artist)?> FindTrackAsync(string artist, string title);
    Task<string?> FindTrackArtworkUrlAsync(string artist, string title);
    Task<List<(string id, string name)>> GetUserPlaylistsAsync();
}

public class SpotifyService : ISpotifyService
{
    private readonly HttpClient _http;
    private readonly AppSettings _settings;

    private string? _accessToken;
    private DateTime _accessTokenExpiresAt;

    public SpotifyService(HttpClient httpClient, AppSettings settings)
    {
        _http = httpClient;
        _settings = settings;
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
            var url = $"https://api.spotify.com/v1/playlists/{_settings.SpotifyPlaylistId}/tracks";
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
        var url = $"https://api.spotify.com/v1/playlists/{_settings.SpotifyPlaylistId}/tracks?fields=items(track(uri)),next&limit=100";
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

    // Returns list of playlist tracks with uri, track name and joined artist names
    public async Task<List<(string uri, string name, string artist)>> GetPlaylistTracksAsync()
    {
        await EnsureAccessTokenAsync();
        var list = new List<(string uri, string name, string artist)>();
        var url = $"https://api.spotify.com/v1/playlists/{_settings.SpotifyPlaylistId}/tracks?fields=items(track(uri,name,artists(name))),next&limit=100";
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
                    if (item.TryGetProperty("track", out var track))
                    {
                        var uri = track.TryGetProperty("uri", out var u) ? u.GetString() : null;
                        var name = track.TryGetProperty("name", out var n) ? n.GetString() : null;
                        string artistJoined = string.Empty;
                        if (track.TryGetProperty("artists", out var artists))
                        {
                            var names = artists.EnumerateArray().Select(a => a.GetProperty("name").GetString() ?? string.Empty);
                            artistJoined = string.Join(" ", names);
                        }
                        if (!string.IsNullOrEmpty(uri)) list.Add((uri, name ?? string.Empty, artistJoined));
                    }
                }
            }
            url = root.TryGetProperty("next", out var next) && next.ValueKind == JsonValueKind.String ? next.GetString() : null;
        }
        return list;
    }

    public async Task<string?> FindTrackUriAsync(string artist, string title)
    {
        var result = await FindTrackAsync(artist, title);
        return result?.uri;
    }

    public async Task<(string? uri, string name, string artist)?> FindTrackAsync(string artist, string title)
    {
        // Normalize artist: replace " feat. " with ", " before searching for better results
        var normalizedArtist = NormalizeArtistName(artist);

        var (result, foundGoodMatch) = await SearchTrackAsync(normalizedArtist, title);

        // If normalized search didn't work and we modified the artist, try the original
        if ((result == null || !foundGoodMatch) && !normalizedArtist.Equals(artist, StringComparison.Ordinal))
        {
            var (retryResult, retryFoundGoodMatch) = await SearchTrackAsync(artist, title);

            // Use retry result if it's better (has a result or is a good match)
            if (retryResult != null && (result == null || retryFoundGoodMatch))
            {
                return retryResult;
            }
        }

        // Transliteration fallback: try transliterated artist (+ optionally title) for non-Latin text
        if (result == null || !foundGoodMatch)
        {
            var translitArtist = TransliterateIfNeeded(artist);
            if (!translitArtist.Equals(artist, StringComparison.Ordinal))
            {
                // Stage 1: transliterated artist + original title
                var (tlResult, tlGoodMatch) = await SearchTrackAsync(translitArtist, title);
                if (tlResult != null && (result == null || tlGoodMatch))
                {
                    result = tlResult;
                    foundGoodMatch = tlGoodMatch;
                }

                // Stage 2: transliterated artist + transliterated title
                if (!foundGoodMatch)
                {
                    var translitTitle = TransliterateIfNeeded(title);
                    if (!translitTitle.Equals(title, StringComparison.Ordinal))
                    {
                        var (tl2Result, tl2GoodMatch) = await SearchTrackAsync(translitArtist, translitTitle);
                        if (tl2Result != null && (result == null || tl2GoodMatch))
                        {
                            result = tl2Result;
                            foundGoodMatch = tl2GoodMatch;
                        }
                    }
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Normalizes artist names by replacing " feat. " with ", " for better Spotify search results
    /// </summary>
    private static string NormalizeArtistName(string artist)
    {
        if (string.IsNullOrEmpty(artist))
            return artist;

        // Replace " feat. " with ", " (case-insensitive)
        return artist.Replace(" feat. ", ", ", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<((string? uri, string name, string artist)? result, bool foundGoodMatch)> SearchTrackAsync(string artist, string title)
    {
        await EnsureAccessTokenAsync();
        var query = Uri.EscapeDataString($"track:{title} artist:{artist}");
        var url = $"https://api.spotify.com/v1/search?type=track&limit=5&q={query}";

        // Log request for debugging
        Debug.WriteLine($"[SpotifyService] Search request URL: {url}");
        Debug.WriteLine($"[SpotifyService] Search raw query: track:{title} artist:{artist}");

        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        var resp = await _http.SendAsync(req);
        if (!resp.IsSuccessStatusCode)
            return (null, false);

        // Read response as string so we can log it and then parse
        var respBody = await resp.Content.ReadAsStringAsync();
        Debug.WriteLine($"[SpotifyService] Search response ({(int)resp.StatusCode}): {respBody}");

        using var doc = JsonDocument.Parse(respBody);
        if (!doc.RootElement.TryGetProperty("tracks", out var tracks) ||
        !tracks.TryGetProperty("items", out var items))
            return (null, false);

        // Check if items array is empty (no results)
        var itemsArray = items.EnumerateArray().ToList();
        if (itemsArray.Count == 0)
            return (null, false);

        // Try to find a good match
        foreach (var item in itemsArray)
        {
            var name = item.GetProperty("name").GetString() ?? string.Empty;
            var artists = item.GetProperty("artists").EnumerateArray().Select(a => a.GetProperty("name").GetString() ?? string.Empty);
            var artistsJoined = string.Join(" ", artists);

            bool titleMatches = IsLooseMatch(title, name);
            bool artistMatches = IsLooseMatch(artist, artistsJoined)
                || IsLooseMatch(artist, TransliterateIfNeeded(artistsJoined))
                || IsLooseMatch(TransliterateIfNeeded(artist), artistsJoined);

            // When transliteration cannot bridge the gap (e.g. local file stores an English
            // semantic translation like "not without daria" for "не без дарьи"), fall back to
            // accepting any result where the title matches and the scripts differ — in either
            // direction (local Cyrillic / Spotify Latin, or local Latin / Spotify Cyrillic).
            bool crossScriptArtist = titleMatches
                && (ContainsNonLatinLetters(artist) != ContainsNonLatinLetters(artistsJoined));

            if (titleMatches && (artistMatches || crossScriptArtist))
            {
                var uri = item.GetProperty("uri").GetString();
                return ((uri, name, artistsJoined), true);
            }
        }

        // Fallback to first item (we know at least one exists from the count check)
        var first = itemsArray[0];
        var firstName = first.GetProperty("name").GetString() ?? string.Empty;
        var firstArtists = first.GetProperty("artists").EnumerateArray().Select(a => a.GetProperty("name").GetString() ?? string.Empty);
        var firstUri = first.TryGetProperty("uri", out var u) ? u.GetString() : null;
        return ((firstUri, firstName, string.Join(" ", firstArtists)), false); // This is a fallback, not a good match
    }

    public async Task<string?> FindTrackArtworkUrlAsync(string artist, string title)
    {
        // Normalize artist: replace " feat. " with ", " before searching
        var normalizedArtist = NormalizeArtistName(artist);
        var artworkUrl = await GetArtworkUrlFromSearchAsync(normalizedArtist, title);

        // If normalized search didn't find artwork and we modified the artist, try the original
        if (artworkUrl == null && !normalizedArtist.Equals(artist, StringComparison.Ordinal))
        {
            artworkUrl = await GetArtworkUrlFromSearchAsync(artist, title);
        }

        // Transliteration fallback for non-Latin text
        if (artworkUrl == null)
        {
            var translitArtist = TransliterateIfNeeded(artist);
            if (!translitArtist.Equals(artist, StringComparison.Ordinal))
            {
                // Stage 1: transliterated artist + original title
                artworkUrl = await GetArtworkUrlFromSearchAsync(translitArtist, title);

                // Stage 2: transliterated artist + transliterated title
                if (artworkUrl == null)
                {
                    var translitTitle = TransliterateIfNeeded(title);
                    if (!translitTitle.Equals(title, StringComparison.Ordinal))
                    {
                        artworkUrl = await GetArtworkUrlFromSearchAsync(translitArtist, translitTitle);
                    }
                }
            }
        }

        return artworkUrl;
    }

    private async Task<string?> GetArtworkUrlFromSearchAsync(string artist, string title)
    {
        await EnsureAccessTokenAsync();
        var query = Uri.EscapeDataString($"track:{title} artist:{artist}");
        var url = $"https://api.spotify.com/v1/search?type=track&limit=5&q={query}";

        // Log request for debugging
        Debug.WriteLine($"[SpotifyService] Artwork search request URL: {url}");
        Debug.WriteLine($"[SpotifyService] Artwork search raw query: track:{title} artist:{artist}");

        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        var resp = await _http.SendAsync(req);
        if (!resp.IsSuccessStatusCode)
            return null;

        var respBody = await resp.Content.ReadAsStringAsync();
        Debug.WriteLine($"[SpotifyService] Artwork search response ({(int)resp.StatusCode}): {respBody}");

        using var doc = JsonDocument.Parse(respBody);
        if (!doc.RootElement.TryGetProperty("tracks", out var tracks) ||
        !tracks.TryGetProperty("items", out var items))
            return null;

        var itemsArray = items.EnumerateArray().ToList();
        if (itemsArray.Count == 0)
            return null;

        // Try to find a good match first
        foreach (var item in itemsArray)
        {
            var name = item.GetProperty("name").GetString() ?? string.Empty;
            var artistsProp = item.GetProperty("artists").EnumerateArray()
             .Select(a => a.GetProperty("name").GetString() ?? string.Empty);
            var artistsJoined = string.Join(" ", artistsProp);

            if (IsLooseMatch(artist, artistsJoined) && IsLooseMatch(title, name))
            {
                // Found a good match, extract artwork URL
                if (item.TryGetProperty("album", out var album) &&
                   album.TryGetProperty("images", out var images))
                {
                    var imagesArray = images.EnumerateArray().ToList();
                    if (imagesArray.Count > 0)
                    {
                        // Get the highest quality image (first one is typically 640x640)
                        var firstImage = imagesArray[0];
                        if (firstImage.TryGetProperty("url", out var urlProp))
                        {
                            return urlProp.GetString();
                        }
                    }
                }
            }
        }

        // Fallback to first item
        var first = itemsArray[0];
        if (first.TryGetProperty("album", out var firstAlbum) &&
        firstAlbum.TryGetProperty("images", out var firstImages))
        {
            var imagesArray = firstImages.EnumerateArray().ToList();
            if (imagesArray.Count > 0)
            {
                var firstImage = imagesArray[0];
                if (firstImage.TryGetProperty("url", out var urlProp))
                {
                    return urlProp.GetString();
                }
            }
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

    private static bool ContainsNonLatinLetters(string s)
    {
        return s.Any(c => char.IsLetter(c) && c > '\u024F');
    }

    private static string TransliterateIfNeeded(string s)
    {
        if (string.IsNullOrEmpty(s) || !ContainsNonLatinLetters(s))
            return s;
        return s.Transliterate();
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
        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_settings.SpotifyClientId}:{_settings.SpotifyClientSecret}"));
        using var req = new HttpRequestMessage(HttpMethod.Post, tokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = _settings.SpotifyRefreshToken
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
