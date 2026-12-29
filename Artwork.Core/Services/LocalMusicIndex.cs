using System.Text;
using System.Text.RegularExpressions;
using Artwork.Core.Models;

namespace Artwork.Core.Services;

public sealed class LocalMusicIndex
{
    private readonly Dictionary<string, List<string>> _titles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Artist, string Title, double Seconds)> _tags = new();

    public static LocalMusicIndex Scan(string folder)
    {
        var index = new LocalMusicIndex();
        if (!Directory.Exists(folder)) return index;
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false, IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System
        };
        foreach (var path in Directory.EnumerateFiles(folder, "*", options))
        {
            if (Path.GetExtension(path).ToLowerInvariant() is not (".mp3" or ".m4a")) continue;
            var stem = StripNumber(path);
            index.Add(stem, path);
            var split = stem.IndexOf(" - ", StringComparison.Ordinal);
            if (split > 0) index.Add(stem[(split + 3)..], path);
        }
        return index;
    }

    private void Add(string title, string path)
    {
        var key = Normalize(title);
        if (!_titles.TryGetValue(key, out var files)) _titles[key] = files = [];
        files.Add(path);
    }

    private static string StripNumber(string path) =>
        Regex.Replace(Path.GetFileNameWithoutExtension(path), @"^\s*\d+\s*[-.]\s+", "");

    private static string Normalize(string text) =>
        string.Concat(text.Normalize(NormalizationForm.FormKC).ToUpperInvariant().Replace('Ё', 'Е')
            .Where(char.IsLetterOrDigit));

    internal static bool Matches(MotherlandTrack track, string path, string artist, string title, double seconds)
    {
        if (track.Seconds > 0 && seconds > 0 && Math.Abs(track.Seconds - seconds) > 3) return false;
        var name = Normalize(track.Title);
        var performer = Normalize(track.Artist);
        if (name.Length == 0 || performer.Length == 0) return false;
        var stem = StripNumber(path);
        bool SameArtist(string value) => Normalize(value) == performer || VkCatalogMatch.SameCredits(track.Artist, value);
        bool HasCredits(string text)
        {
            var split = text.IndexOf(" - ", StringComparison.Ordinal);
            return split > 0 && SameArtist(text[..split]) && Normalize(text[(split + 3)..]) == name;
        }
        var explicitName = HasCredits(stem);
        if (string.IsNullOrWhiteSpace(artist) || Normalize(artist) == "VARIOUSARTISTS")
            return explicitName || HasCredits(title);
        return SameArtist(artist) &&
            (Normalize(title) == name || (title.Length == 0 && (explicitName || Normalize(stem) == name)));
    }

    public string? Find(MotherlandTrack track)
    {
        foreach (var key in new[] { Normalize(track.Title), Normalize(track.Artist + track.Title) })
        {
            if (!_titles.TryGetValue(key, out var paths)) continue;
            foreach (var path in paths)
            {
                if (!File.Exists(path)) continue;
                if (!_tags.TryGetValue(path, out var tags))
                {
                    try
                    {
                        using var file = TagLib.File.Create(path);
                        tags = (string.Join(", ", file.Tag.Performers), file.Tag.Title ?? "", file.Properties.Duration.TotalSeconds);
                        _tags[path] = tags;
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException or TagLib.CorruptFileException or TagLib.UnsupportedFormatException)
                    { continue; }
                }
                if (Matches(track, path, tags.Artist, tags.Title, tags.Seconds)) return path;
            }
        }
        return null;
    }
}
