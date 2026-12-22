namespace Artwork.Core.Configuration;

public class AppSettings
{
    public string MusicFolder { get; set; } = string.Empty;
    public string CurrentFolder { get; set; } = string.Empty;
    public string YouTubeFolder { get; set; } = string.Empty;
    public int ArtworkSize { get; set; } = 500;
    public int JpegQuality { get; set; } = 75;
    public string AlbumName { get; set; } = "Russian Indie";

    // Pattern used to extract artist and title from filename (e.g., "%artist% - %title%")
    public string FilenamePattern { get; set; } = "%artist% - %title%";

    // Checkbox settings for scan behavior
    public bool KeepExistingFilename { get; set; } = false;
    public bool KeepExistingAlbum { get; set; } = false;
    public bool AlbumArtistVariousArtists { get; set; } = false;

    // YouTube Data API integration settings
    public bool YouTubeEnabled { get; set; }
    public string YouTubeClientId { get; set; } = string.Empty;
    public string YouTubeClientSecret { get; set; } = string.Empty;
    public string YouTubeRefreshToken { get; set; } = string.Empty;
    public string YouTubePlaylistName { get; set; } = string.Empty;
    public string YouTubePlaylistId { get; set; } = string.Empty;
    public string YouTubeRedirectUri { get; set; } = "http://127.0.0.1:54321/";
    public string[] YouTubeScopes { get; set; } = ["https://www.googleapis.com/auth/youtube.force-ssl"];
}
