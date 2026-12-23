using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using AnyAscii;
using Artwork.Core.Configuration;

namespace Artwork.Core.Services;

public interface IYouTubeService
{
    Task<IReadOnlyList<(string Id, string Name)>> GetUserPlaylistsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<YouTubePlaylistEntry>> GetPlaylistTracksAsync(CancellationToken cancellationToken = default);
    Task<YouTubeTrackMatch?> FindTrackAsync(
        string artist,
        string title,
        IProgress<string>? status = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<YouTubePlaylistAddResult>> AddVideoIdsToPlaylistAsync(
        IReadOnlyList<string> videoIds,
        IProgress<YouTubePlaylistAddProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed record YouTubeTrackMatch(string VideoId, string Title, string Channel, bool NeedsReview);
public sealed record YouTubePlaylistAddProgress(int Completed, int Total, string Message);
public sealed record YouTubePlaylistAddResult(
    string VideoId,
    YouTubePlaylistAddOutcome Outcome,
    string? Error = null);

public enum YouTubePlaylistAddOutcome
{
    Added,
    AlreadyPresent,
    Failed
}

public sealed class YouTubeService(HttpClient httpClient, AppSettings settings) : IYouTubeService
{
    private const string ApiBaseUrl = "https://www.googleapis.com/youtube/v3";
    private static readonly TimeSpan MinimumSearchInterval = TimeSpan.FromMilliseconds(1250);
    private static readonly TimeSpan DefaultRateLimitDelay = TimeSpan.FromSeconds(65);
    private readonly SemaphoreSlim _searchRateGate = new(1, 1);
    private string? _accessToken;
    private DateTime _accessTokenExpiresAt;
    private DateTime _nextSearchAllowedAtUtc;

    public async Task<IReadOnlyList<(string Id, string Name)>> GetUserPlaylistsAsync(
        CancellationToken cancellationToken = default)
    {
        var playlists = new List<(string Id, string Name)>();
        string? pageToken = null;
        do
        {
            var url = $"{ApiBaseUrl}/playlists?part=snippet&mine=true&maxResults=50";
            if (!string.IsNullOrWhiteSpace(pageToken))
            {
                url += $"&pageToken={Uri.EscapeDataString(pageToken)}";
            }

            using var document = await GetAsync(url, cancellationToken);
            if (document.RootElement.TryGetProperty("items", out var items))
            {
                foreach (var item in items.EnumerateArray())
                {
                    var id = item.TryGetProperty("id", out var idElement) ? idElement.GetString() : null;
                    var name = item.TryGetProperty("snippet", out var snippet) &&
                               snippet.TryGetProperty("title", out var titleElement)
                        ? WebUtility.HtmlDecode(titleElement.GetString())
                        : null;
                    if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name))
                    {
                        playlists.Add((id, name));
                    }
                }
            }

            pageToken = ReadNextPageToken(document.RootElement);
        } while (!string.IsNullOrWhiteSpace(pageToken));

        return playlists.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyList<YouTubePlaylistEntry>> GetPlaylistTracksAsync(
        CancellationToken cancellationToken = default)
    {
        var playlistId = Uri.EscapeDataString(settings.YouTubePlaylistId);
        var tracks = new List<YouTubePlaylistEntry>();
        string? pageToken = null;
        do
        {
            var url = $"{ApiBaseUrl}/playlistItems?part=snippet,contentDetails&playlistId={playlistId}&maxResults=50";
            if (!string.IsNullOrWhiteSpace(pageToken))
            {
                url += $"&pageToken={Uri.EscapeDataString(pageToken)}";
            }

            using var document = await GetAsync(url, cancellationToken);
            if (document.RootElement.TryGetProperty("items", out var items))
            {
                foreach (var item in items.EnumerateArray())
                {
                    var snippet = item.GetProperty("snippet");
                    var contentDetails = item.GetProperty("contentDetails");
                    var videoId = contentDetails.TryGetProperty("videoId", out var videoIdElement)
                        ? videoIdElement.GetString()
                        : null;
                    if (string.IsNullOrWhiteSpace(videoId))
                    {
                        continue;
                    }

                    var title = snippet.TryGetProperty("title", out var titleElement)
                        ? WebUtility.HtmlDecode(titleElement.GetString()) ?? string.Empty
                        : string.Empty;
                    var channel = snippet.TryGetProperty("videoOwnerChannelTitle", out var ownerElement)
                        ? WebUtility.HtmlDecode(ownerElement.GetString()) ?? string.Empty
                        : snippet.TryGetProperty("channelTitle", out var channelElement)
                            ? WebUtility.HtmlDecode(channelElement.GetString()) ?? string.Empty
                            : string.Empty;
                    tracks.Add(new YouTubePlaylistEntry(item.GetProperty("id").GetString()!, videoId, title, channel));
                }
            }

            pageToken = ReadNextPageToken(document.RootElement);
        } while (!string.IsNullOrWhiteSpace(pageToken));

        return tracks;
    }

    internal async Task RemoveEntryAsync(YouTubePlaylistEntry entry, CancellationToken token)
    {
        var url = $"{ApiBaseUrl}/playlistItems?id={Uri.EscapeDataString(entry.ItemId)}";
        using var check = await GetAsync(url + "&part=snippet", token);
        var items = check.RootElement.GetProperty("items");
        if (items.GetArrayLength() != 1) throw new InvalidOperationException("Playlist entry unavailable.");
        var snippet = items[0].GetProperty("snippet");
        if (snippet.GetProperty("playlistId").GetString() != settings.YouTubePlaylistId ||
            snippet.GetProperty("resourceId").GetProperty("videoId").GetString() != entry.VideoId)
            throw new InvalidOperationException("Playlist entry changed.");
        using var request = new HttpRequestMessage(HttpMethod.Delete, url);
        using var result = await SendAsync(request, token);
    }

    public async Task<YouTubeTrackMatch?> FindTrackAsync(
        string artist,
        string title,
        IProgress<string>? status = null,
        CancellationToken cancellationToken = default)
    {
        var queries = new[] { $"{artist} {title}", $"{title} {GetPrimaryArtist(artist)}" };
        for (var attempt = 0; attempt < queries.Length; attempt++)
        {
            var query = Uri.EscapeDataString(queries[attempt]);
            var category = attempt == 0 ? "&videoCategoryId=10" : "";
            var url = $"{ApiBaseUrl}/search?part=snippet&type=video{category}&maxResults=25&q={query}";
            using var document = await SearchAsync(url, status, cancellationToken);
            if (!document.RootElement.TryGetProperty("items", out var items)) continue;
            var best = items.EnumerateArray()
                .Select(item => CreateMatch(item, artist, title))
                .Where(result => result is not null)
                .OrderByDescending(result => result!.Value.Score)
                .Select(result => result!.Value.Match)
                .FirstOrDefault();
            if (best != null) return best;
        }
        return null;
    }

    public async Task<IReadOnlyList<YouTubePlaylistAddResult>> AddVideoIdsToPlaylistAsync(
        IReadOnlyList<string> videoIds,
        IProgress<YouTubePlaylistAddProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var distinctIds = videoIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToList();
        var existingVideoIds = (await GetPlaylistTracksAsync(cancellationToken))
            .Select(track => track.VideoId)
            .ToHashSet(StringComparer.Ordinal);
        var results = new List<YouTubePlaylistAddResult>(distinctIds.Count);
        for (var index = 0; index < distinctIds.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var videoId = distinctIds[index];
            if (existingVideoIds.Contains(videoId))
            {
                results.Add(new YouTubePlaylistAddResult(videoId, YouTubePlaylistAddOutcome.AlreadyPresent));
                progress?.Report(new YouTubePlaylistAddProgress(
                    index + 1,
                    distinctIds.Count,
                    $"Processed {index + 1}/{distinctIds.Count}: already present."));
                continue;
            }

            var body = new
            {
                snippet = new
                {
                    playlistId = settings.YouTubePlaylistId,
                    resourceId = new
                    {
                        kind = "youtube#video",
                        videoId
                    }
                }
            };

            var result = await AddPlaylistItemWithRecoveryAsync(
                videoId,
                body,
                index,
                distinctIds.Count,
                progress,
                cancellationToken);
            results.Add(result);
            if (result.Outcome == YouTubePlaylistAddOutcome.Added)
            {
                existingVideoIds.Add(videoId);
            }

            var outcome = result.Outcome switch
            {
                YouTubePlaylistAddOutcome.Added => "added",
                YouTubePlaylistAddOutcome.AlreadyPresent => "already present",
                _ => "failed"
            };
            progress?.Report(new YouTubePlaylistAddProgress(
                index + 1,
                distinctIds.Count,
                $"Processed {index + 1}/{distinctIds.Count}: {outcome}."));
        }

        return results;
    }

    internal static List<(YouTubePlaylistEntry Track, int Position)> PlanOrder(
        IReadOnlyList<YouTubePlaylistEntry> current, IReadOnlyList<string> library)
    {
        var ranks = library.Distinct().Select((id, i) => (id, i)).ToDictionary(pair => pair.id, pair => pair.i);
        var ordered = new Queue<YouTubePlaylistEntry>(current.Where(t => ranks.ContainsKey(t.VideoId)).OrderBy(t => ranks[t.VideoId]));
        // Keep playlist-only entries in their original slots.
        var target = current.Select(t => ranks.ContainsKey(t.VideoId) ? ordered.Dequeue() : t).ToArray();
        List<(YouTubePlaylistEntry, int)> Plan(IEnumerable<int> positions)
        {
            var working = current.ToList();
            var moves = new List<(YouTubePlaylistEntry, int)>();
            foreach (var i in positions)
            {
                if (working[i] == target[i]) continue;
                working.Remove(target[i]);
                working.Insert(i, target[i]);
                moves.Add((target[i], i));
            }
            return moves;
        }
        var indices = Enumerable.Range(0, target.Length);
        var forward = Plan(indices);
        var backward = Plan(indices.Reverse());
        return forward.Count <= backward.Count ? forward : backward;
    }

    internal async Task SortPlaylistAsync(IReadOnlyList<string> library, CancellationToken token)
    {
        var current = await GetPlaylistTracksAsync(token);
        var moves = PlanOrder(current, library);
        foreach (var (track, position) in moves)
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, $"{ApiBaseUrl}/playlistItems?part=snippet")
            {
                Content = JsonContent.Create(new
                {
                    id = track.ItemId,
                    snippet = new
                    {
                        playlistId = settings.YouTubePlaylistId,
                        resourceId = new { kind = "youtube#video", videoId = track.VideoId },
                        position
                    }
                })
            };
            using var response = await SendAsync(request, token);
            if (response.RootElement.GetProperty("snippet").GetProperty("position").GetInt32() != position)
                throw new InvalidOperationException("YouTube не подтвердил позицию трека.");
        }
    }

    private async Task<YouTubePlaylistAddResult> AddPlaylistItemWithRecoveryAsync(
        string videoId,
        object body,
        int index,
        int total,
        IProgress<YouTubePlaylistAddProgress>? progress,
        CancellationToken cancellationToken)
    {
        const int maximumConflictAttempts = 3;
        for (var attempt = 1; attempt <= maximumConflictAttempts; attempt++)
        {
            try
            {
                await PostAsync($"{ApiBaseUrl}/playlistItems?part=snippet", body, cancellationToken);
                return new YouTubePlaylistAddResult(videoId, YouTubePlaylistAddOutcome.Added);
            }
            catch (YouTubeApiException exception) when (exception.StatusCode == HttpStatusCode.Conflict)
            {
                if (attempt == maximumConflictAttempts)
                {
                    break;
                }

                var delay = TimeSpan.FromSeconds(attempt * 2);
                progress?.Report(new YouTubePlaylistAddProgress(
                    index,
                    total,
                    $"YouTube reported a conflict for item {index + 1}/{total}. Retrying in {delay.TotalSeconds:0} seconds..."));
                await Task.Delay(delay, cancellationToken);
            }
            catch (YouTubeApiException exception) when (
                exception.StatusCode == HttpStatusCode.TooManyRequests && attempt < maximumConflictAttempts)
            {
                var delay = exception.RetryAfter is { } retryAfter && retryAfter > TimeSpan.Zero
                    ? retryAfter
                    : DefaultRateLimitDelay;
                progress?.Report(new YouTubePlaylistAddProgress(
                    index,
                    total,
                    $"YouTube add limit reached at item {index + 1}/{total}. Retrying in {Math.Ceiling(delay.TotalSeconds):0} seconds..."));
                await Task.Delay(delay, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return new YouTubePlaylistAddResult(
                    videoId,
                    YouTubePlaylistAddOutcome.Failed,
                    exception.Message);
            }
        }

        try
        {
            var currentVideoIds = (await GetPlaylistTracksAsync(cancellationToken))
                .Select(track => track.VideoId)
                .ToHashSet(StringComparer.Ordinal);
            if (currentVideoIds.Contains(videoId))
            {
                return new YouTubePlaylistAddResult(videoId, YouTubePlaylistAddOutcome.AlreadyPresent);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new YouTubePlaylistAddResult(
                videoId,
                YouTubePlaylistAddOutcome.Failed,
                $"Unable to verify the playlist after repeated conflicts: {exception.Message}");
        }

        return new YouTubePlaylistAddResult(
            videoId,
            YouTubePlaylistAddOutcome.Failed,
            "YouTube returned HTTP 409 after three attempts and the item was not found in the playlist.");
    }

    private async Task<JsonDocument> GetAsync(string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        return await SendAsync(request, cancellationToken);
    }

    private async Task<JsonDocument> SearchAsync(
        string url,
        IProgress<string>? status,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            await WaitForSearchSlotAsync(cancellationToken);
            try
            {
                return await GetAsync(url, cancellationToken);
            }
            catch (YouTubeApiException exception) when (
                exception.StatusCode == HttpStatusCode.TooManyRequests && attempt == 0)
            {
                var delay = exception.RetryAfter is { } retryAfter && retryAfter > TimeSpan.Zero
                    ? retryAfter
                    : DefaultRateLimitDelay;
                status?.Report(
                    $"Лимит поиска YouTube. Повтор через {Math.Ceiling(delay.TotalSeconds):0} с…");
                await DelayAllSearchesAsync(delay, cancellationToken);
            }
        }
    }

    private async Task WaitForSearchSlotAsync(CancellationToken cancellationToken)
    {
        await _searchRateGate.WaitAsync(cancellationToken);
        try
        {
            var delay = _nextSearchAllowedAtUtc - DateTime.UtcNow;
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken);
            }

            _nextSearchAllowedAtUtc = DateTime.UtcNow + MinimumSearchInterval;
        }
        finally
        {
            _searchRateGate.Release();
        }
    }

    private async Task DelayAllSearchesAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        await _searchRateGate.WaitAsync(cancellationToken);
        try
        {
            _nextSearchAllowedAtUtc = DateTime.UtcNow + delay;
        }
        finally
        {
            _searchRateGate.Release();
        }

        await Task.Delay(delay, cancellationToken);
    }

    private async Task PostAsync(string url, object body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body)
        };
        using var document = await SendAsync(request, cancellationToken);
    }

    private async Task<JsonDocument> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await EnsureAccessTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var retryAfter = response.Headers.RetryAfter?.Delta;
            if (retryAfter is null && response.Headers.RetryAfter?.Date is { } retryDate)
            {
                retryAfter = retryDate - DateTimeOffset.UtcNow;
            }

            throw new YouTubeApiException(
                response.StatusCode,
                retryAfter,
                $"YouTube API request failed with HTTP {(int)response.StatusCode}: {ReadApiError(content, response.ReasonPhrase)}");
        }

        return JsonDocument.Parse(string.IsNullOrWhiteSpace(content) ? "{}" : content);
    }

    private async Task EnsureAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_accessToken) && DateTime.UtcNow < _accessTokenExpiresAt)
        {
            return;
        }

        using var response = await httpClient.PostAsync(
            "https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = settings.YouTubeClientId,
                ["client_secret"] = settings.YouTubeClientSecret,
                ["refresh_token"] = settings.YouTubeRefreshToken,
                ["grant_type"] = "refresh_token"
            }),
            cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var error = ReadApiError(content, response.ReasonPhrase);
            if (error == "invalid_grant")
                throw new InvalidOperationException("Google отклонил сохранённый вход. Открой «Настройки» и нажми «Войти в YouTube».");
            throw new InvalidOperationException($"YouTube access-token refresh failed: {error}");
        }

        using var document = JsonDocument.Parse(content);
        _accessToken = document.RootElement.GetProperty("access_token").GetString();
        if (string.IsNullOrWhiteSpace(_accessToken))
        {
            throw new InvalidOperationException("Google returned an empty YouTube access token.");
        }

        var expiresIn = document.RootElement.TryGetProperty("expires_in", out var expiresElement)
            ? expiresElement.GetInt32()
            : 3600;
        _accessTokenExpiresAt = DateTime.UtcNow.AddSeconds(Math.Max(60, expiresIn - 60));
    }

    private static (YouTubeTrackMatch Match, int Score)? CreateMatch(JsonElement item, string artist, string title)
    {
        if (!item.TryGetProperty("id", out var id) ||
            !id.TryGetProperty("videoId", out var videoIdElement) ||
            string.IsNullOrWhiteSpace(videoIdElement.GetString()) ||
            !item.TryGetProperty("snippet", out var snippet))
        {
            return null;
        }

        var resultTitle = snippet.TryGetProperty("title", out var titleElement)
            ? WebUtility.HtmlDecode(titleElement.GetString()) ?? string.Empty
            : string.Empty;
        var channel = snippet.TryGetProperty("channelTitle", out var channelElement)
            ? WebUtility.HtmlDecode(channelElement.GetString()) ?? string.Empty
            : string.Empty;

        if (!IsPossibleMatch(resultTitle, channel, artist, title)) return null;

        var normalizedTitle = Normalize(resultTitle);
        var normalizedChannel = Normalize(channel);
        var exact = new YouTubePlaylistEntry("search", "", resultTitle, channel).Matches(artist, title);
        var score = exact ? 200 : 100;
        if (normalizedChannel.EndsWith("topic", StringComparison.Ordinal))
        {
            score += 20;
        }
        if (normalizedTitle.Contains("officialaudio", StringComparison.Ordinal))
        {
            score += 15;
        }
        else if (normalizedTitle.Contains("officialvideo", StringComparison.Ordinal) ||
                 normalizedTitle.Contains("officialmusicvideo", StringComparison.Ordinal))
        {
            score += 8;
        }

        if (ContainsEquivalentPhrase(channel, GetPrimaryArtist(artist)))
        {
            score += 5;
        }

        return (new YouTubeTrackMatch(videoIdElement.GetString()!, resultTitle, channel, !exact), score);
    }

    internal static bool IsPossibleMatch(string resultTitle, string channel, string artist, string title)
    {
        if (string.IsNullOrWhiteSpace(artist) || string.IsNullOrWhiteSpace(title) ||
            HasUnrequestedVariant(resultTitle, artist, title) || !ContainsEquivalentPhrase(resultTitle, title))
            return false;

        var primary = GetPrimaryArtist(artist);
        if (ContainsEquivalentPhrase(resultTitle, primary) || ContainsEquivalentPhrase(channel, primary)) return true;

        // A translated artist alias is only a suggestion, even on a Topic channel.
        if (!channel.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase) ||
            Normalize(resultTitle) != Normalize(title)) return false;
        var name = Normalize(primary.Transliterate());
        return name.Length >= 6 && Tokenize(channel[..^8].Transliterate()).Any(word =>
            Math.Abs(word.Length - name.Length) <= 1 && Consonants(word) == Consonants(name) &&
            Consonants(name).Length >= 4);
    }

    private static string Consonants(string name) => Regex.Replace(name, "[aeiouy]", "");

    private static string Normalize(string value) =>
        new(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static bool ContainsEquivalentPhrase(string candidate, string expected)
    {
        if (ContainsTokenSequence(Tokenize(candidate), Tokenize(expected)))
        {
            return true;
        }

        return ContainsTokenSequence(
            Tokenize(candidate.Transliterate()),
            Tokenize(expected.Transliterate()));
    }

    private static bool ContainsTokenSequence(IReadOnlyList<string> candidate, IReadOnlyList<string> expected)
    {
        if (expected.Count == 0 || candidate.Count < expected.Count)
        {
            return false;
        }

        for (var start = 0; start <= candidate.Count - expected.Count; start++)
        {
            var matches = true;
            for (var offset = 0; offset < expected.Count; offset++)
            {
                if (!string.Equals(candidate[start + offset], expected[offset], StringComparison.Ordinal))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return true;
            }
        }

        return false;
    }

    private static string GetPrimaryArtist(string artist)
    {
        var parts = Regex.Split(
            artist,
            @"\s+(?:feat(?:uring)?|ft)\.?\s+|\s*[,;&]\s*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return parts.FirstOrDefault()?.Trim() ?? artist.Trim();
    }

    private static bool HasUnrequestedVariant(string remoteTitle, string artist, string localTitle)
    {
        var remainingTokens = Tokenize(remoteTitle);
        RemoveTokens(remainingTokens, Tokenize(localTitle));
        RemoveTokens(remainingTokens, Tokenize(artist));

        return remainingTokens.Any(token => UnwantedVariantTokens.Contains(token));
    }

    private static List<string> Tokenize(string value) =>
        Regex.Matches(value.Normalize().ToLowerInvariant().Replace('ё', 'е'), @"[\p{L}\p{N}]+", RegexOptions.CultureInvariant)
            .Select(match => match.Value)
            .ToList();

    private static void RemoveTokens(List<string> source, IEnumerable<string> tokensToRemove)
    {
        foreach (var token in tokensToRemove)
        {
            var index = source.FindIndex(value => string.Equals(value, token, StringComparison.Ordinal));
            if (index >= 0)
            {
                source.RemoveAt(index);
            }
        }
    }

    private static readonly HashSet<string> UnwantedVariantTokens = new(StringComparer.Ordinal)
    {
        "reaction", "review", "реакция", "реакции", "разбор", "обзор", "урок", "tutorial", "podcast",
        "live",
        "concert",
        "acoustic",
        "remix",
        "cover",
        "karaoke",
        "instrumental",
        "nightcore",
        "slowed",
        "sped",
        "reverb",
        "rehearsal",
        "demo",
        "лайв",
        "живой",
        "живая",
        "живое",
        "концерт",
        "акустика",
        "акустический",
        "ремикс",
        "кавер",
        "инструментал"
    };

    private static string? ReadNextPageToken(JsonElement root) =>
        root.TryGetProperty("nextPageToken", out var tokenElement) ? tokenElement.GetString() : null;

    private static string ReadApiError(string content, string? fallback)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            if (root.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.Object && error.TryGetProperty("message", out var message))
                {
                    return message.GetString() ?? fallback ?? "Unknown error";
                }
                if (error.ValueKind == JsonValueKind.String)
                {
                    return error.GetString() ?? fallback ?? "Unknown error";
                }
            }
        }
        catch (JsonException)
        {
            // Fall back to the HTTP reason phrase when Google did not return JSON.
        }

        return fallback ?? "Unknown error";
    }

    private sealed class YouTubeApiException(
        HttpStatusCode statusCode,
        TimeSpan? retryAfter,
        string message) : InvalidOperationException(message)
    {
        public HttpStatusCode StatusCode { get; } = statusCode;
        public TimeSpan? RetryAfter { get; } = retryAfter;
    }
}
