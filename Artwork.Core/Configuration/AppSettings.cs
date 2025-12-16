namespace Artwork.Core.Configuration;

public class AppSettings
{
    public string MusicFolder { get; set; } = string.Empty;
    public string SpotifyFolder { get; set; } = string.Empty;
    public int ArtworkSize { get; set; } = 500;
    public int JpegQuality { get; set; } = 75;
    public string AlbumName { get; set; } = "Russian Indie";

    // Pattern used to extract artist and title from filename (e.g., "%artist% - %title%")
    public string FilenamePattern { get; set; } = "%artist% - %title%";

    // Checkbox settings for scan behavior
    public bool KeepExistingFilename { get; set; } = false;
    public bool KeepExistingAlbum { get; set; } = false;
    public bool AlbumArtistVariousArtists { get; set; } = false;

    // Spotify integration settings
    public bool SpotifyEnabled { get; set; } = false;
    public string SpotifyClientId { get; set; } = string.Empty;
    public string SpotifyClientSecret { get; set; } = string.Empty;
    public string SpotifyRefreshToken { get; set; } = string.Empty;
    public string SpotifyPlaylistName { get; set; } = string.Empty;
    public string SpotifyPlaylistId { get; set; } = string.Empty;

    // Redirect URI must match the one registered in Spotify dashboard (e.g., http://127.0.0.1:54321/callback)
    public string SpotifyRedirectUri { get; set; } = "http://127.0.0.1:54321/callback";

    // Scopes needed to modify playlists
    public string[] SpotifyScopes { get; set; } = ["playlist-modify-private", "playlist-modify-public"];
}
