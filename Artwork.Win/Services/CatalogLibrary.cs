using System.IO;
using System.Net;
using System.Net.Http;
using Artwork.Core.Models;
using Artwork.Core.Services;

namespace Artwork.Win.Services;

internal sealed record CatalogEntry(CatalogSong Song, bool Rejected, string? LocalPath, bool Active);

// A cache read and its network refresh share one folder scan. A later file change starts a new load.
internal sealed class CatalogLibrary(string folder)
{
    private LocalMusicIndex? _local;

    public Task<List<CatalogEntry>> ReadAsync(CancellationToken token) =>
        Task.Run(() => Read(null, token), token);

    public async Task<List<CatalogEntry>> RefreshAsync(int port, CancellationToken token)
    {
        using var client = new HttpClient(new HttpClientHandler
        {
            Proxy = new WebProxy("http://127.0.0.1:" + port),
            AllowAutoRedirect = false
        }) { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 16_000_000 };

        var json = await client.GetStringAsync(MotherlandCatalog.Endpoint, token).ConfigureAwait(false);
        return await Task.Run(() => Read(json, token), token).ConfigureAwait(false);
    }

    private List<CatalogEntry> Read(string? json, CancellationToken token)
    {
        using var db = new MotherlandCatalog(AppPaths.Catalog);
        MotherlandQueue queue;
        try { queue = MotherlandQueue.Load(AppPaths.VkQueue); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        {
            // A damaged legacy cache must not prevent the independent catalog from opening.
            queue = new();
        }
        if (queue.Tracks.Count > 0) db.ImportLegacyRejections(queue);
        if (json != null)
        {
            var tracks = MotherlandCatalog.Parse(json);
            token.ThrowIfCancellationRequested();
            db.Update(tracks, queue);
        }

        var entries = new List<CatalogEntry>();
        foreach (var (song, rejected, active) in db.Read())
        {
            token.ThrowIfCancellationRequested();
            _local ??= LocalMusicIndex.Scan(folder);
            entries.Add(new(song, rejected, _local.Find(song.Track), active));
        }
        return entries;
    }

    public static void SetRejected(string id, bool rejected)
    {
        using var db = new MotherlandCatalog(AppPaths.Catalog);
        db.Reject(id, rejected);
    }
}
