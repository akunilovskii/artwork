using System.Text.Json;
using System.Linq;

namespace Artwork.Services;

public interface IItunesService
{
    Task<string> SearchForCoverArtAsync(string artist, string title);
}

public class ItunesService : IItunesService
{
    private readonly HttpClient httpClient;

    public ItunesService(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    public async Task<string> SearchForCoverArtAsync(string artist, string title)
    {
        try
        {
            var term = Uri.EscapeDataString($"{artist} {title}");
            var url = $"https://itunes.apple.com/search?term={term}&entity=song&limit=5";
            var response = await httpClient.GetStringAsync(url);
            using var doc = JsonDocument.Parse(response);
            var root = doc.RootElement;
            
            if (!root.TryGetProperty("results", out var results)) 
                return null;

            foreach (var result in results.EnumerateArray())
            {
                if (IsMatchingTrack(result, artist, title))
                {
                    var artworkUrl = GetArtworkUrl(result);
                    if (!string.IsNullOrEmpty(artworkUrl))
                        return artworkUrl;
                }
            }

            // Fallback to first result if no exact match
            return GetArtworkUrl(results.EnumerateArray().FirstOrDefault());
        }
        catch
        {
            return null;
        }
    }

    private static bool IsMatchingTrack(JsonElement result, string artist, string title)
    {
        var resultArtist = result.GetProperty("artistName").GetString() ?? "";
        var resultTrack = result.GetProperty("trackName").GetString() ?? "";

        return Normalize(resultArtist).Contains(Normalize(artist)) && 
               Normalize(resultTrack).Contains(Normalize(title));
    }

    private static string GetArtworkUrl(JsonElement result)
    {
        if (result.ValueKind == JsonValueKind.Undefined || 
            !result.TryGetProperty("artworkUrl100", out var artwork))
            return null;

        var url = artwork.GetString();
        return string.IsNullOrEmpty(url) ? null : url.Replace("100x100bb.jpg", "600x600bb.jpg");
    }

    private static string Normalize(string input) => 
        new string(input.ToLowerInvariant()
            .Where(c => !char.IsPunctuation(c) && !char.IsWhiteSpace(c))
            .ToArray());
}