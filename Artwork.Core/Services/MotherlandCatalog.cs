using System.Text.Json;
using Artwork.Core.Models;
using Microsoft.Data.Sqlite;

namespace Artwork.Core.Services;

public sealed record CatalogSong(MotherlandTrack Track, DateTimeOffset Added, string? Artwork, string? Album = null)
{
    private string Query(string title) => "https://vk.ru/audio?q=" + Uri.EscapeDataString(Track.Artist + " " + title);
    public string SearchUri => Query(Track.Title);
    public string? AlbumSearchUri => string.IsNullOrWhiteSpace(Album) ? null : Query(Album);
    public string? Cover => Artwork?.Replace("%%", "100x100");
}

public sealed class MotherlandCatalog : IDisposable
{
    public const string Endpoint = "https://api.music.yandex.net/playlist/5ffab0df-4c13-f251-b800-4684449fbb42";
    private readonly SqliteConnection _db;

    static MotherlandCatalog() => SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());

    public MotherlandCatalog(string path)
    {
        _db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        _db.Open();
        using var setup = _db.CreateCommand();
        setup.CommandText = """
            CREATE TABLE IF NOT EXISTS songs(
                id TEXT PRIMARY KEY, metadata TEXT NOT NULL, active INTEGER NOT NULL,
                first_seen TEXT DEFAULT CURRENT_TIMESTAMP, last_seen TEXT DEFAULT CURRENT_TIMESTAMP,
                rejected INTEGER NOT NULL DEFAULT 0);
            """;
        setup.ExecuteNonQuery();
    }

    public static List<CatalogSong> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var result = doc.RootElement.GetProperty("result");
        var entries = result.GetProperty("tracks");
        if (entries.GetArrayLength() == 0 || entries.GetArrayLength() != result.GetProperty("trackCount").GetInt32())
            throw new InvalidDataException("Incomplete playlist");
        var songs = new List<CatalogSong>();
        foreach (var entry in entries.EnumerateArray())
        {
            var track = entry.GetProperty("track");
            var id = track.GetProperty("id").ToString();
            string artists = string.Join(", ", track.GetProperty("artists").EnumerateArray().Select(a => a.GetProperty("name").GetString()));
            var title = track.GetProperty("title").GetString();
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artists) || !long.TryParse(id, out _))
                throw new InvalidDataException("Missing song identity");
            if (track.TryGetProperty("version", out var version) && !string.IsNullOrWhiteSpace(version.GetString()))
                title += $" ({version.GetString()})";
            var seconds = (int)Math.Round(track.GetProperty("durationMs").GetDouble() / 1000);
            string? cover = null;
            if (track.TryGetProperty("coverUri", out var image) && image.GetString() is { } address &&
                address.StartsWith("avatars.yandex.net/get-music-content/", StringComparison.Ordinal))
                cover = "https://" + address;
            string? album = null;
            if (track.TryGetProperty("albums", out var albums) && albums.ValueKind == JsonValueKind.Array &&
                albums.GetArrayLength() > 0 && albums[0].ValueKind == JsonValueKind.Object &&
                albums[0].TryGetProperty("title", out var name) && name.ValueKind == JsonValueKind.String)
                album = name.GetString()?.Trim();
            songs.Add(new(new("ya:" + id, title, artists, true, seconds), entry.GetProperty("timestamp").GetDateTimeOffset(), cover, album));
        }
        return songs.OrderByDescending(x => x.Added).DistinctBy(x => x.Track.Key).ToList();
    }

    public void ImportLegacyRejections(MotherlandQueue legacy)
    {
        using var transaction = _db.BeginTransaction();
        using var command = _db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version";
        if (Convert.ToInt32(command.ExecuteScalar()) != 0) return;

        // Reconcile ratings made in the VK list after the first catalog import only once.
        command.CommandText = """
            UPDATE songs SET rejected=1
            WHERE active=1 AND rejected=0
              AND json_extract(metadata, '$.Track.Artist')=$artist
              AND json_extract(metadata, '$.Track.Title')=$title
              AND json_extract(metadata, '$.Track.Seconds')>0
              AND abs(json_extract(metadata, '$.Track.Seconds')-$seconds)<=3
            """;
        var artist = command.Parameters.Add("$artist", SqliteType.Text);
        var title = command.Parameters.Add("$title", SqliteType.Text);
        var seconds = command.Parameters.Add("$seconds", SqliteType.Integer);
        foreach (var track in legacy.Tracks.Where(t => t.Seconds > 0 && legacy.Decisions.GetValueOrDefault(t.Key) == "skip"))
        {
            artist.Value = track.Artist;
            title.Value = track.Title;
            seconds.Value = track.Seconds;
            command.ExecuteNonQuery();
        }
        command.CommandText = "PRAGMA user_version=1";
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    public void Update(IReadOnlyList<CatalogSong> songs, MotherlandQueue legacy)
    {
        if (songs.Count == 0) throw new InvalidDataException("Empty playlist");
        var rejected = legacy.Tracks.Where(x => legacy.Decisions.GetValueOrDefault(x.Key) == "skip").ToLookup(x => x.Fallback, StringComparer.OrdinalIgnoreCase);
        using var transaction = _db.BeginTransaction();
        using var cmd = _db.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = "UPDATE songs SET active=0";
        cmd.ExecuteNonQuery();
        cmd.CommandText = """
            INSERT INTO songs(id, metadata, active, rejected) VALUES($id,$data,1,$skip)
            ON CONFLICT(id) DO UPDATE SET active=1,metadata=excluded.metadata,last_seen=CURRENT_TIMESTAMP
            """;
        var id = cmd.Parameters.Add("$id", SqliteType.Text);
        var data = cmd.Parameters.Add("$data", SqliteType.Text);
        var skip = cmd.Parameters.Add("$skip", SqliteType.Integer);
        foreach (var song in songs)
        {
            var t = song.Track;
            id.Value = t.Key;
            data.Value = JsonSerializer.Serialize(song);
            skip.Value = rejected[t.Fallback].Any(x => x.Seconds > 0 && t.Seconds > 0 && Math.Abs(x.Seconds - t.Seconds) <= 3) ? 1 : 0;
            cmd.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public List<(CatalogSong Song, bool Rejected, bool Active)> Read()
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText = "SELECT metadata,rejected,active FROM songs ORDER BY rowid";
        using var reader = cmd.ExecuteReader();
        var rows = new List<(CatalogSong Song, bool Rejected, bool Active)>();
        while (reader.Read())
            rows.Add((JsonSerializer.Deserialize<CatalogSong>(reader.GetString(0))!, reader.GetBoolean(1), reader.GetBoolean(2)));
        return rows.OrderByDescending(row => row.Song.Added).ToList();
    }

    public void Reject(string key, bool value)
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText = "UPDATE songs SET rejected=$value WHERE id=$key";
        cmd.Parameters.AddWithValue("$key", key);
        cmd.Parameters.AddWithValue("$value", value);
        cmd.ExecuteNonQuery();
    }

    public void Dispose() => _db.Dispose();
}
