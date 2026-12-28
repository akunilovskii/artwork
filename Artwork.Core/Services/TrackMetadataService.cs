using System.Text.RegularExpressions;
using Artwork.Core.Configuration;
using Artwork.Core.Models;
using TagLib;

namespace Artwork.Core.Services;

internal sealed class TrackMetadataService(AppSettings settings)
{
    private readonly Regex _filenamePattern = CreateFilenamePattern(settings.FilenamePattern);
    private readonly string _folderName = new DirectoryInfo(settings.MusicFolder).Name;

    public TrackInfo? Inspect(Tag tag, string path)
    {
        var artist = tag.FirstPerformer?.Trim();
        if (string.IsNullOrEmpty(artist)) artist = tag.JoinedPerformers?.Trim() ?? "";
        var title = tag.Title?.Trim() ?? "";
        var album = tag.Album?.Trim() ?? "";
        var albumArtist = tag.FirstAlbumArtist?.Trim() ?? "";
        var hasArtwork = tag.Pictures is { Length: > 0 };
        if (artist.Length > 0 && title.Length > 0 && albumArtist.Length > 0 &&
            (album.Length > 0 || settings.KeepExistingAlbum) && hasArtwork) return null;

        if (artist.Length == 0 || title.Length == 0)
        {
            var match = _filenamePattern.Match(Path.GetFileNameWithoutExtension(path));
            if (artist.Length == 0) artist = match.Groups["artist"].Value.Trim();
            if (title.Length == 0) title = match.Groups["title"].Value.Trim();
        }
        if (album.Length == 0 && !settings.KeepExistingAlbum) album = _folderName;
        if (settings.AlbumArtistVariousArtists) albumArtist = "Various Artists";
        else if (albumArtist.Length == 0) albumArtist = artist;
        return new TrackInfo(artist, title, albumArtist, album, hasArtwork);
    }

    public static void Apply(Tag tag, TrackInfo track, byte[]? jpeg)
    {
        // Preserve existing credits, including multiple performers, and never replace a user's cover.
        if (string.IsNullOrWhiteSpace(tag.FirstPerformer)) tag.Performers = [track.Artist];
        if (string.IsNullOrWhiteSpace(tag.Title)) tag.Title = track.Title;
        if (string.IsNullOrWhiteSpace(tag.Album) && track.Album.Length > 0) tag.Album = track.Album;
        if (tag.FirstAlbumArtist != track.AlbumArtist) tag.AlbumArtists = [track.AlbumArtist];
        if (jpeg is { Length: > 0 } && tag.Pictures is not { Length: > 0 })
            tag.Pictures = [new Picture(jpeg) { Type = PictureType.FrontCover, MimeType = "image/jpeg" }];
    }

    private static Regex CreateFilenamePattern(string configuredPattern)
    {
        const string defaultPattern = "%artist% - %title%";
        var effectivePattern = string.IsNullOrWhiteSpace(configuredPattern) ? defaultPattern : configuredPattern.Trim();
        if (!effectivePattern.Contains("%artist%", StringComparison.OrdinalIgnoreCase) ||
            !effectivePattern.Contains("%title%", StringComparison.OrdinalIgnoreCase))
        {
            effectivePattern = defaultPattern;
        }

        var expression = Regex.Escape(effectivePattern);
        expression = Regex.Replace(
            expression,
            Regex.Escape("%artist%"),
            "(?<artist>.+?)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        expression = Regex.Replace(
            expression,
            Regex.Escape("%title%"),
            "(?<title>.+?)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        return new Regex(
            $"^{expression}$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
