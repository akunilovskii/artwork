namespace Artwork.Models;

public class TrackInfo
{
    public string FilePath { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? AlbumArtist { get; set; }
    public string? Album { get; set; }

    public bool HasValidMetadata => !string.IsNullOrWhiteSpace(Artist) && !string.IsNullOrWhiteSpace(Title);
}
