namespace Artwork.Core.Models;

internal sealed record TrackInfo(string Artist, string Title, string AlbumArtist, string Album, bool HasArtwork)
{
    public bool CanProcess => Artist.Length > 0 && Title.Length > 0;
}
