using TagLib;

namespace Artwork.Models;

public class TrackInfo
{
    public string FilePath { get; set; }
    public string Artist { get; set; }
    public string Title { get; set; }
    public string AlbumArtist { get; set; }
    public string Album { get; set; }

    public bool HasValidMetadata => !string.IsNullOrWhiteSpace(Artist) && !string.IsNullOrWhiteSpace(Title);
}