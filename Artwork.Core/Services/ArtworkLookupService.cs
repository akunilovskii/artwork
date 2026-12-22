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

    public async Task<string?> SearchForCoverArtAsync(string artist, string title)
    {
        var term = Uri.EscapeDataString($"{artist} {title}");
        var url = $"https://itunes.apple.com/search?term={term}&entity=song&limit=5";
        using var response = await httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"iTunes artwork lookup failed with HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).");
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(responseStream);
        var root = doc.RootElement;

        if (!root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("iTunes artwork lookup returned an unexpected response.");
        }

        foreach (var result in results.EnumerateArray())
        {
            if (IsMatchingTrack(result, artist, title))
            {
                var artworkUrl = GetArtworkUrl(result);
                if (!string.IsNullOrEmpty(artworkUrl))
                    return artworkUrl;
            }
        }

        // Fallback to first result if no exact match.
        return GetArtworkUrl(results.EnumerateArray().FirstOrDefault());
    }

    private static bool IsMatchingTrack(JsonElement result, string artist, string title)
    {
        var resultArtist = result.TryGetProperty("artistName", out var an) ? (an.GetString() ?? string.Empty) : string.Empty;
        var resultTrack = result.TryGetProperty("trackName", out var tn) ? (tn.GetString() ?? string.Empty) : string.Empty;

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
