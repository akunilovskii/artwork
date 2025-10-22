namespace Artwork.Configuration;

public class AppSettings
{
    public string MusicFolder { get; init; } = @"\\PI\ExtremePro\Music\Russian Music";
    public string HtmlReportPath { get; init; } = "missing_artwork.html";
    public int ArtworkSize { get; init; } = 500;
    public int JpegQuality { get; init; } = 70;
    public string DefaultAlbum { get; init; } = "Russian Indie";

    // Spotify integration settings
    public bool EnableSpotify { get; init; } = true;
    public string SpotifyClientId { get; init; } = "34fc1229bb144bd3a10b1f809c07c510";
    public string SpotifyClientSecret { get; init; } = "be4f8a9bb8ec418a9ff96689afe3ca4f";
    public string SpotifyRefreshToken { get; set; } = "AQB-yd6EobQ91ZNd09H8KDFBHdE0_bsXJENHlqqbfyqSZRJqOZeMwZGMRgh_fXqplCnLVAjUevYjWaUYeJwFq50mXq-CtPM1rX2dauEiZhYGY7q3s0iYYaMqvLGv1F0nbas";
    public string SpotifyPlaylistId { get; init; } = "20yCDm11gIsDclsdCDXWrC";

    // Redirect URI must match the one registered in Spotify dashboard (e.g., http://127.0.0.1:54321/callback)
    public string SpotifyRedirectUri { get; init; } = "http://127.0.0.1:54321/callback";

    // Scopes needed to modify playlists
    public string[] SpotifyScopes { get; init; } = new[] { "playlist-modify-private", "playlist-modify-public" };
}