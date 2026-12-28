using System.Text.Json;
using Artwork.Core.Models;
using Microsoft.Data.Sqlite;

namespace Artwork.Core.Services;

public sealed record CatalogSong(MotherlandTrack Track, DateTimeOffset Added, string? Artwork)
{
    public string SearchUri => "https://vk.ru/audio?q=" + Uri.EscapeDataString(Track.Artist + " " + Track.Title);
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
            songs.Add(new(new("ya:" + id, title, artists, true, seconds), entry.GetProperty("timestamp").GetDateTimeOffset(), cover));
        }
        return songs.OrderByDescending(x => x.Added).DistinctBy(x => x.Track.Key).ToList();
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
