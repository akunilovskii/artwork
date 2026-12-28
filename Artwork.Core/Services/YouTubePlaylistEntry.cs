namespace Artwork.Core.Services;

public sealed record YouTubePlaylistEntry(string ItemId, string VideoId, string Title, string Channel)
{
    private static string Clean(string text) => string.Concat(text.Normalize().ToLowerInvariant()
        .Replace('ё', 'е').Where(char.IsLetterOrDigit));

    internal static (string Artist, string Title) Key(string artist, string title) => (Clean(artist), Clean(title));

    internal IEnumerable<(string Artist, string Title)> Keys()
    {
        var channel = Channel.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase) ? Channel[..^8] : Channel;
        yield return Key(channel, Title);
        var parts = Title.Split([" - ", " – ", " \u2014 "], 2, StringSplitOptions.None);
        if (parts.Length == 2) yield return Key(parts[0], parts[1]);
    }

    public bool Matches(string artist, string title)
    {
        var key = Key(artist, title);
        return key.Artist.Length > 0 && key.Title.Length > 0 && !string.IsNullOrWhiteSpace(ItemId) && Keys().Contains(key);
    }
}

public sealed class PlaylistIndex
{
    private readonly Dictionary<(string Artist, string Title), YouTubePlaylistEntry> _exact = [];
    private readonly Dictionary<string, YouTubePlaylistEntry> _byVideo = new(StringComparer.Ordinal);
    private readonly YouTubePlaylistEntry[] _entries;

    public PlaylistIndex(IEnumerable<YouTubePlaylistEntry> tracks)
    {
        _entries = tracks.ToArray();
        foreach (var track in _entries)
        {
            _byVideo.TryAdd(track.VideoId, track);
            foreach (var key in track.Keys())
                _exact.TryAdd(key, track);
        }
    }

    public YouTubePlaylistEntry? ByVideo(string? id) => id == null ? null : _byVideo.GetValueOrDefault(id);

    public bool Contains(string artist, string title) => Exact(artist, title) != null;

    private YouTubePlaylistEntry? Exact(string artist, string title)
    {
        var key = YouTubePlaylistEntry.Key(artist, title);
        return key.Artist.Length > 0 && key.Title.Length > 0 ? _exact.GetValueOrDefault(key) : null;
    }

    public YouTubePlaylistEntry? Find(string artist, string title, string? videoId, out bool review)
    {
        review = false;
        var exact = Exact(artist, title);
        if (exact != null) return exact;
        if (!string.IsNullOrEmpty(videoId) && ByVideo(videoId) is { } known)
            return known;
        review = true;
        return _entries.FirstOrDefault(t => YouTubeMatcher.IsPossibleMatch(t.Title, t.Channel, artist, title));
    }
}
