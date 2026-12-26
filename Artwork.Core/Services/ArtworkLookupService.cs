using System.Text.Json;

namespace Artwork.Services;

public interface IArtworkLookupService
{
    Task<string?> SearchForCoverArtAsync(string artist, string title);
}

// Formerly ItunesService. Uses Apple iTunes Search API to resolve album artwork.
public class ArtworkLookupService : IArtworkLookupService
{
    private readonly HttpClient httpClient;

    public ArtworkLookupService(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    public Task<string?> SearchForCoverArtAsync(string artist, string title) =>
        SearchForCoverArtAsync(artist, title, null, CancellationToken.None);

    public async Task<string?> SearchForCoverArtAsync(string artist, string title, double? seconds, CancellationToken token)
    {
        var term = Uri.EscapeDataString($"{artist} {title}");
        var url = $"https://itunes.apple.com/search?term={term}&entity=song&limit=5";
        if (seconds.HasValue) url += "&country=ru";
        using var response = await httpClient.GetAsync(url, token);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"iTunes artwork lookup failed with HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).");
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync(token);
        using var doc = await JsonDocument.ParseAsync(responseStream, cancellationToken: token);
        var root = doc.RootElement;

        if (!root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("iTunes artwork lookup returned an unexpected response.");
        }

        foreach (var result in results.EnumerateArray())
        {
            if (IsMatchingTrack(result, artist, title, seconds))
            {
                var artworkUrl = GetArtworkUrl(result);
                if (!string.IsNullOrEmpty(artworkUrl))
                    return artworkUrl;
            }
        }

        return null;
    }

    private static bool IsMatchingTrack(JsonElement result, string artist, string title, double? seconds)
    {
        var resultArtist = result.TryGetProperty("artistName", out var an) ? (an.GetString() ?? string.Empty) : string.Empty;
        var resultTrack = result.TryGetProperty("trackName", out var tn) ? (tn.GetString() ?? string.Empty) : string.Empty;

        if (seconds.HasValue)
        {
            return seconds > 0 && result.TryGetProperty("trackTimeMillis", out var duration) &&
                   duration.TryGetDouble(out var milliseconds) && Math.Abs(milliseconds / 1000 - seconds.Value) <= 3 &&
                   Normalize(resultArtist) == Normalize(artist) && Normalize(resultTrack) == Normalize(title);
        }

        return Normalize(resultArtist).Contains(Normalize(artist)) &&
               Normalize(resultTrack).Contains(Normalize(title));
    }

    private static string? GetArtworkUrl(JsonElement result)
    {
        if (result.ValueKind == JsonValueKind.Undefined ||
            !result.TryGetProperty("artworkUrl100", out var artwork))
            return null;

        var url = artwork.GetString();
        return string.IsNullOrEmpty(url) ? null : url.Replace("100x100bb.jpg", "600x600bb.jpg");
    }

    private static string Normalize(string input) =>
        new string((input ?? string.Empty).ToLowerInvariant()
            .Where(c => !char.IsPunctuation(c) && !char.IsWhiteSpace(c))
            .ToArray());
}
