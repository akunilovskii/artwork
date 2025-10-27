using System.Text.RegularExpressions;
using Artwork.Models;
using TagLib;

namespace Artwork.Core.Services;

public interface ITrackMetadataService
{
    Task<TrackInfo> ExtractTrackInfoAsync(string filePath);
    Task UpdateTrackMetadataAsync(TrackInfo trackInfo);
}

public partial class TrackMetadataService(string defaultAlbum = "Russian Indie", string pattern = "%artist% - %title%") : ITrackMetadataService
{
    [GeneratedRegex(@"^(.+?)\s*-\s*(.+)$", RegexOptions.Compiled)]
    private static partial Regex TrackNamePattern();
    private readonly string defaultAlbum = defaultAlbum;
    private readonly string pattern = pattern;

    public async Task<TrackInfo> ExtractTrackInfoAsync(string filePath)
    {
        var tfile = TagLib.File.Create(filePath);
        var artist = tfile.Tag.FirstPerformer?.Trim();
        if (string.IsNullOrEmpty(artist))
            artist = tfile.Tag.JoinedPerformers?.Trim();

        var trackInfo = new TrackInfo
        {
            FilePath = filePath,
            Artist = artist ?? string.Empty,
            Title = tfile.Tag.Title?.Trim() ?? string.Empty,
            AlbumArtist = tfile.Tag.AlbumArtists?.FirstOrDefault()?.Trim(),
            Album = tfile.Tag.Album?.Trim()
        };

        // If metadata is missing, try to extract from filename
        if (string.IsNullOrWhiteSpace(trackInfo.Artist) || string.IsNullOrWhiteSpace(trackInfo.Title))
        {
            var name = Path.GetFileNameWithoutExtension(filePath);
            var match = TrackNamePattern().Match(name);
            if (match.Success)
            {
                if (string.IsNullOrWhiteSpace(trackInfo.Artist))
                    trackInfo.Artist = match.Groups[1].Value.Trim();
                if (string.IsNullOrWhiteSpace(trackInfo.Title))
                    trackInfo.Title = match.Groups[2].Value.Trim();
            }
        }

        return trackInfo;
    }

    public async Task UpdateTrackMetadataAsync(TrackInfo trackInfo)
    {
        var tfile = TagLib.File.Create(trackInfo.FilePath);
        tfile.Tag.Performers = [trackInfo.Artist];
        tfile.Tag.AlbumArtists = [trackInfo.Artist];
        tfile.Tag.Title = trackInfo.Title;
        tfile.Tag.Album = string.IsNullOrWhiteSpace(trackInfo.Album) ? defaultAlbum : trackInfo.Album;
        await Task.Run(() => tfile.Save());
    }
}
