using System.Text.RegularExpressions;
using Artwork.Models;
using TagLib;

namespace Artwork.Services;

public interface ITrackMetadataService
{
    Task<TrackInfo> ExtractTrackInfoAsync(string filePath);
    Task UpdateTrackMetadataAsync(TrackInfo trackInfo);
}

public class TrackMetadataService : ITrackMetadataService
{
    private static readonly Regex TrackNamePattern = new(@"^(.+?)\s*-\s*(.+)$", RegexOptions.Compiled);
    private readonly string defaultAlbum;

    public TrackMetadataService(string defaultAlbum = "Russian Indie")
    {
        this.defaultAlbum = defaultAlbum;
    }

    public async Task<TrackInfo> ExtractTrackInfoAsync(string filePath)
    {
        var tfile = TagLib.File.Create(filePath);
        var trackInfo = new TrackInfo
        {
            FilePath = filePath,
            Artist = tfile.Tag.FirstPerformer?.Trim() ?? tfile.Tag.JoinedPerformers?.Trim(),
            Title = tfile.Tag.Title?.Trim(),
            AlbumArtist = tfile.Tag.AlbumArtists?.FirstOrDefault()?.Trim(),
            Album = tfile.Tag.Album
        };

        if (!trackInfo.HasValidMetadata)
        {
            var name = Path.GetFileNameWithoutExtension(filePath);
            var match = TrackNamePattern.Match(name);
            if (match.Success)
            {
                trackInfo.Artist ??= match.Groups[1].Value.Trim();
                trackInfo.Title ??= match.Groups[2].Value.Trim();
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
        tfile.Tag.Album = trackInfo.Album ?? defaultAlbum;
        await Task.Run(() => tfile.Save());
    }
}