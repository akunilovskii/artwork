namespace Artwork.Core.Services;

public sealed record YouTubePlaylistEntry(string ItemId, string VideoId, string Title, string Channel)
{
    // Deletion requires stricter identification than the discovery search.
    public bool Matches(string artist, string title)
    {
        static string Clean(string text) => string.Concat(text.Normalize().ToLowerInvariant()
            .Replace('ё', 'е').Where(char.IsLetterOrDigit));

        var performer = Clean(artist);
        var song = Clean(title);
        if (performer.Length == 0 || song.Length == 0 || string.IsNullOrWhiteSpace(ItemId)) return false;
        var channel = Channel.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase) ? Channel[..^8] : Channel;
        var parts = Title.Split([" - ", " – ", " \u2014 "], 2, StringSplitOptions.None);
        return (Clean(channel) == performer && Clean(Title) == song)
            || (parts.Length == 2 && Clean(parts[0]) == performer && Clean(parts[1]) == song);
    }
}
