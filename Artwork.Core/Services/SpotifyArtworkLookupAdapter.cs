namespace Artwork.Services;

/// <summary>
/// Adapter that allows ISpotifyService to be used as IArtworkLookupService
/// </summary>
public class SpotifyArtworkLookupAdapter(ISpotifyService spotifyService) : IArtworkLookupService
{
    private readonly ISpotifyService _spotifyService = spotifyService;

    public async Task<string?> SearchForCoverArtAsync(string artist, string title)
    {
      return await _spotifyService.FindTrackArtworkUrlAsync(artist, title);
    }
}
