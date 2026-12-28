using Artwork.Core.Configuration;
using Artwork.Core.Models;

namespace Artwork.Core.Services;

public interface IScanWorkflowService
{
    Task<IReadOnlyList<ScanResultItem>> InspectAsync(AppSettings settings, CancellationToken token = default);
    Task<IReadOnlyList<ScanResultItem>> RepairAsync(AppSettings settings, IReadOnlySet<string> approved, CancellationToken token = default);
}

public sealed class ScanWorkflowService(IArtworkLookupService lookup, IArtworkService artwork) : IScanWorkflowService
{
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    public Task<IReadOnlyList<ScanResultItem>> InspectAsync(AppSettings settings, CancellationToken token = default) =>
        RunAsync(settings, null, token);

    public Task<IReadOnlyList<ScanResultItem>> RepairAsync(AppSettings settings, IReadOnlySet<string> approved, CancellationToken token = default) =>
        RunAsync(settings, approved ?? throw new ArgumentNullException(nameof(approved)), token);

    private Task<IReadOnlyList<ScanResultItem>> RunAsync(AppSettings settings, IReadOnlySet<string>? approved, CancellationToken token) =>
        Task.Run<IReadOnlyList<ScanResultItem>>(async () =>
        {
            Validate(settings);
            var metadata = new TrackMetadataService(settings);
            var results = new List<ScanResultItem>();
            foreach (var path in Directory.EnumerateFiles(settings.MusicFolder, "*.mp3", SearchOption.TopDirectoryOnly))
            {
                token.ThrowIfCancellationRequested();
                if (approved != null && !approved.Contains(path)) continue;
                try
                {
                    using var file = TagLib.File.Create(path);
                    var track = metadata.Inspect(file.Tag, path);
                    if (track == null) continue;
                    var status = !track.CanProcess ? FileCheckStatus.MissingMetadata
                        : approved == null ? FileCheckStatus.Ready
                        : await RepairFileAsync(file, track, settings, token);
                    results.Add(new(path, status));
                }
                catch (Exception) when (!token.IsCancellationRequested)
                {
                    results.Add(new(path, FileCheckStatus.Error));
                }
            }
            return results;
        }, token);

    private async Task<FileCheckStatus> RepairFileAsync(TagLib.File file, TrackInfo track, AppSettings settings, CancellationToken token)
    {
        byte[]? jpeg = null;
        if (!track.HasArtwork)
        {
            var url = await lookup.SearchForCoverArtAsync(track.Artist, track.Title, token: token);
            if (!string.IsNullOrWhiteSpace(url))
            {
                try { jpeg = await artwork.DownloadJpegAsync(url, settings.ArtworkSize, settings.JpegQuality, token); }
                catch (Exception ex) when (!token.IsCancellationRequested &&
                    ex is HttpRequestException or IOException or ArgumentException or OperationCanceledException)
                {
                    // Artwork is optional. Still save the approved tags and report the missing cover.
                }
            }
        }

        await _writeGate.WaitAsync(token);
        try
        {
            TrackMetadataService.Apply(file.Tag, track, jpeg);
            file.Save();
        }
        finally { _writeGate.Release(); }
        return track.HasArtwork || jpeg is { Length: > 0 } ? FileCheckStatus.Updated : FileCheckStatus.MissingCover;
    }

    private static void Validate(AppSettings settings)
    {
        if (!Directory.Exists(settings.MusicFolder)) throw new DirectoryNotFoundException(settings.MusicFolder);
        if (settings.ArtworkSize is < 64 or > 4096) throw new ArgumentOutOfRangeException(nameof(settings.ArtworkSize));
        if (settings.JpegQuality is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(settings.JpegQuality));
    }
}
