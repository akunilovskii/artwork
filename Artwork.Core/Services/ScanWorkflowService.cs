using Artwork.Core.Configuration;
using Artwork.Core.Models;
using Artwork.Models;
using Artwork.Services;

namespace Artwork.Core.Services;

public interface IScanWorkflowService
{
    Task<IReadOnlyList<ScanResultItem>> RunAsync(
        ScanRequest request,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed class ScanWorkflowService(
    IArtworkLookupService artworkLookup,
    IArtworkService artworkService) : IScanWorkflowService
{
    private readonly SemaphoreSlim _fileWriteSemaphore = new(1, 1);

    public async Task<IReadOnlyList<ScanResultItem>> RunAsync(
        ScanRequest request,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var settings = request.Settings;
        Validate(settings);
        var albumName = ResolveAlbumName(settings);
        var metadata = new TrackMetadataService(albumName, settings.FilenamePattern);

        var rows = await ScanAsync(settings, metadata, request.EmbedArtwork, progress, cancellationToken);

        if (request.EmbedArtwork)
        {
            await ApplyAsync(rows, settings, metadata, progress, cancellationToken);
        }

        Renumber(rows);
        progress?.Report(new ScanProgress(100, request.EmbedArtwork
            ? $"Processed {rows.Count} files requiring attention."
            : $"Found {rows.Count} files missing tags or artwork."));
        return rows;
    }

    private static async Task<List<ScanResultItem>> ScanAsync(
        AppSettings settings,
        ITrackMetadataService metadata,
        bool markPending,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var scanRoot = ResolveScanRoot(settings);
        var files = await Task.Run(
            () => Directory.EnumerateFiles(scanRoot, "*.mp3", SearchOption.AllDirectories).ToList(),
            cancellationToken);
        var results = new List<ScanResultItem>();

        for (var index = 0; index < files.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var filePath = files[index];
            var filename = Path.GetFileName(filePath);
            progress?.Report(new ScanProgress(Percent(index, files.Count), $"Scanning {index + 1}/{files.Count}: {filename}"));

            try
            {
                var tags = await ReadTagsAsync(filePath, cancellationToken);
                if (tags.HasArtwork && tags.HasArtist && tags.HasTitle && tags.HasAlbum && tags.HasAlbumArtist)
                {
                    continue;
                }

                // Always resolve missing Artist/Title values from the configured filename pattern.
                // KeepExistingFilename controls physical renaming only; this workflow never renames files.
                var track = await metadata.ExtractTrackInfoAsync(filePath);

                results.Add(new ScanResultItem
                {
                    FilePath = filePath,
                    Filename = filename,
                    Artist = track.Artist,
                    AlbumArtist = track.AlbumArtist ?? string.Empty,
                    Title = track.Title,
                    Album = track.Album ?? string.Empty,
                    Artwork = track.HasValidMetadata
                        ? (markPending ? "Pending" : tags.HasArtwork ? "Yes" : "No")
                        : GetMissingMetadataStatus(track)
                });
            }
            catch (Exception exception)
            {
                results.Add(new ScanResultItem
                {
                    FilePath = filePath,
                    Filename = filename,
                    Artwork = $"Error: {exception.Message}"
                });
            }
        }

        return results;
    }

    private async Task ApplyAsync(
        List<ScanResultItem> rows,
        AppSettings settings,
        ITrackMetadataService metadata,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        if (settings.KeepExistingAlbum)
        {
            var defaultAlbum = ResolveAlbumName(settings);
            foreach (var group in rows.Where(CanProcess).GroupBy(row => string.IsNullOrWhiteSpace(row.Album) ? defaultAlbum : row.Album))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var first = group.First();
                string? coverUrl;
                try
                {
                    coverUrl = await FindArtworkAsync(first.Artist, first.Title);
                }
                catch (Exception exception)
                {
                    foreach (var row in group)
                    {
                        row.Artwork = $"Error: Artwork lookup failed: {exception.Message}";
                    }
                    continue;
                }
                foreach (var row in group)
                {
                    await ApplyRowAsync(row, settings, metadata, coverUrl, cancellationToken);
                }
            }
        }
        else
        {
            for (var index = 0; index < rows.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var row = rows[index];
                progress?.Report(new ScanProgress(Percent(index, rows.Count), $"Updating {index + 1}/{rows.Count}: {row.Filename}"));
                if (!CanProcess(row))
                {
                    continue;
                }

                try
                {
                    var coverUrl = await FindArtworkAsync(row.Artist, row.Title);
                    await ApplyRowAsync(row, settings, metadata, coverUrl, cancellationToken);
                }
                catch (Exception exception)
                {
                    row.Artwork = $"Error: Artwork lookup failed: {exception.Message}";
                }
            }
        }
    }

    private async Task ApplyRowAsync(
        ScanResultItem row,
        AppSettings settings,
        ITrackMetadataService metadata,
        string? coverUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            var track = await metadata.ExtractTrackInfoAsync(row.FilePath);
            if (!track.HasValidMetadata)
            {
                row.Artwork = GetMissingMetadataStatus(track);
                return;
            }

            var tags = await ReadTagsAsync(row.FilePath, cancellationToken);
            if (string.IsNullOrWhiteSpace(track.Album) && !settings.KeepExistingAlbum)
            {
                track.Album = ResolveAlbumName(settings);
            }

            track.AlbumArtist = settings.AlbumArtistVariousArtists
                ? "Various Artists"
                : string.IsNullOrWhiteSpace(track.AlbumArtist) ? track.Artist : track.AlbumArtist;

            if (!tags.HasArtwork && !string.IsNullOrWhiteSpace(coverUrl))
            {
                await metadata.UpdateTrackMetadataAndEmbedArtworkAsync(
                    track, coverUrl, settings.ArtworkSize, settings.JpegQuality, artworkService, _fileWriteSemaphore);
                row.Artwork = "✓ Embedded";
            }
            else
            {
                await _fileWriteSemaphore.WaitAsync(cancellationToken);
                try
                {
                    await metadata.UpdateTrackMetadataAsync(track);
                    row.Artwork = tags.HasArtwork ? "Yes" : "Not found";
                }
                finally
                {
                    _fileWriteSemaphore.Release();
                }
            }

            row.Artist = track.Artist;
            row.Title = track.Title;
            row.Album = track.Album ?? string.Empty;
            row.AlbumArtist = track.AlbumArtist ?? string.Empty;
        }
        catch (Exception exception)
        {
            row.Artwork = $"Error: {exception.Message}";
        }
    }

    private async Task<string?> FindArtworkAsync(string artist, string title) =>
        string.IsNullOrWhiteSpace(artist) || string.IsNullOrWhiteSpace(title)
            ? null
            : await artworkLookup.SearchForCoverArtAsync(artist, title);

    private static bool CanProcess(ScanResultItem row) =>
        !string.IsNullOrWhiteSpace(row.FilePath) &&
        !row.Artwork.StartsWith("Error:", StringComparison.OrdinalIgnoreCase) &&
        !row.Artwork.StartsWith("Skipped:", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(row.Artwork, "N/A", StringComparison.OrdinalIgnoreCase);

    private static string GetMissingMetadataStatus(TrackInfo track)
    {
        var missingFields = new List<string>();
        if (string.IsNullOrWhiteSpace(track.Artist))
        {
            missingFields.Add("Artist");
        }
        if (string.IsNullOrWhiteSpace(track.Title))
        {
            missingFields.Add("Title");
        }

        return $"Skipped: missing {string.Join(" and ", missingFields)}";
    }

    private static Task<TagSnapshot> ReadTagsAsync(string filePath, CancellationToken cancellationToken) => Task.Run(() =>
    {
        using var file = TagLib.File.Create(filePath);
        var artist = file.Tag.FirstPerformer?.Trim() ?? file.Tag.JoinedPerformers?.Trim() ?? string.Empty;
        var albumArtist = file.Tag.AlbumArtists?.FirstOrDefault()?.Trim() ?? string.Empty;
        return new TagSnapshot(
            file.Tag.Pictures is { Length: > 0 },
            artist,
            file.Tag.Title?.Trim() ?? string.Empty,
            file.Tag.Album?.Trim() ?? string.Empty,
            albumArtist);
    }, cancellationToken);

    private static int Percent(int index, int total) => total == 0 ? 100 : (int)Math.Round(index * 100d / total);

    private static void Renumber(IList<ScanResultItem> rows)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            rows[index].Number = index + 1;
        }
    }

    private static void Validate(AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.MusicFolder) || !Directory.Exists(settings.MusicFolder))
        {
            throw new InvalidOperationException("Music folder is invalid or does not exist.");
        }

        var scanRoot = ResolveScanRoot(settings);
        if (!Directory.Exists(scanRoot))
        {
            throw new InvalidOperationException("The selected current folder does not exist.");
        }

        if (settings.ArtworkSize is < 64 or > 4096)
        {
            throw new InvalidOperationException("Artwork size must be between 64 and 4096.");
        }

        if (settings.JpegQuality is < 1 or > 100)
        {
            throw new InvalidOperationException("JPEG quality must be between 1 and 100.");
        }
    }

    private static string ResolveScanRoot(AppSettings settings)
    {
        var musicRoot = Path.GetFullPath(settings.MusicFolder);
        if (string.IsNullOrWhiteSpace(settings.CurrentFolder))
        {
            return musicRoot;
        }

        var selected = Path.GetFullPath(Path.Combine(musicRoot, settings.CurrentFolder));
        var rootWithSeparator = musicRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!selected.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The selected current folder must be inside the Music folder.");
        }

        return selected;
    }

    private static string ResolveAlbumName(AppSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.CurrentFolder))
        {
            var normalized = settings.CurrentFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var folderName = Path.GetFileName(normalized);
            if (!string.IsNullOrWhiteSpace(folderName))
            {
                return folderName;
            }
        }

        return string.IsNullOrWhiteSpace(settings.AlbumName) ? "Russian Indie" : settings.AlbumName;
    }

    private sealed record TagSnapshot(bool HasArtwork, string Artist, string Title, string Album, string AlbumArtist)
    {
        public bool HasArtist => !string.IsNullOrWhiteSpace(Artist);
        public bool HasTitle => !string.IsNullOrWhiteSpace(Title);
        public bool HasAlbum => !string.IsNullOrWhiteSpace(Album);
        public bool HasAlbumArtist => !string.IsNullOrWhiteSpace(AlbumArtist);
    }
}
