namespace Artwork.Core.Configuration;

public record WindowSize(double Width, double Height, bool Maximized);
public record PlaybackBookmark(string? Filename, string? VkKey, string Artist, string Title, double Seconds, double Duration);

public record YouTubeSuggestion(string Artist, string Title, string Id, string Channel, string VideoTitle, double Seconds);

public record VerifiedMatch(string Artist, string Title, string VideoId, double Seconds);

public class AppSettings
{
    public string? Appearance { get; set; }
    public WindowSize? Window { get; set; }
    public int? Volume { get; set; }
    public int FilterMode { get; set; } = 4;
    public bool? YandexCatalog { get; set; }
    public int CatalogFilter { get; set; }
    public PlaybackBookmark? Playback { get; set; }
    public string MusicFolder { get; set; } = string.Empty;
    public int ArtworkSize { get; set; } = 500;
    public int JpegQuality { get; set; } = 75;

    // Pattern used to extract artist and title from filename (e.g., "%artist% - %title%")
    public string FilenamePattern { get; set; } = "%artist% - %title%";

    // Checkbox settings for scan behavior
    public bool KeepExistingAlbum { get; set; } = false;
    public bool AlbumArtistVariousArtists { get; set; } = false;

    // YouTube Data API integration settings
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasYouTubeCredentials => !string.IsNullOrWhiteSpace(YouTubeClientId) &&
        !string.IsNullOrWhiteSpace(YouTubeClientSecret) && !string.IsNullOrWhiteSpace(YouTubeRefreshToken);

    public Dictionary<string, VerifiedMatch> VerifiedMatches { get; set; } = [];
    public Dictionary<string, YouTubeSuggestion> YouTubeSuggestions { get; set; } = [];
    public string YouTubeClientId { get; set; } = string.Empty;
    public string YouTubeClientSecret { get; set; } = string.Empty;
    public string YouTubeRefreshToken { get; set; } = string.Empty;
    public string YouTubePlaylistName { get; set; } = string.Empty;
    public string YouTubePlaylistId { get; set; } = string.Empty;
    public string YouTubeRedirectUri { get; set; } = "http://127.0.0.1:54321/";
    public string[] YouTubeScopes { get; set; } = ["https://www.googleapis.com/auth/youtube.force-ssl"];
}
