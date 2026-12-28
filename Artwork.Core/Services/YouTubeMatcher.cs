using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using AnyAscii;

namespace Artwork.Core.Services;

public static class YouTubeMatcher
{
    internal static List<string> Queries(string artist, string title, double seconds)
    {
        var primary = GetPrimaryArtist(artist);
        var latin = primary.Transliterate();
        var queries = new List<string> { $"{artist} {title}", $"\"{title}\" \"{primary}\" Topic" };
        if (seconds > 0)
        {
            if (latin != primary) queries.Add($"\"{latin}\" {title.Transliterate()} music");
            queries.Add($"\"{title}\" \"Release - Topic\"");
        }
        queries.Add($"{title} {primary}");
        return queries;
    }

    internal const int ReleaseCreditScore = 50;

    internal static (YouTubeTrackMatch Match, int Score)? CreateMatch(JsonElement item, string artist, string title, double seconds)
    {
        if (!item.TryGetProperty("id", out var id) ||
            !id.TryGetProperty("videoId", out var videoIdElement) ||
            string.IsNullOrWhiteSpace(videoIdElement.GetString()) ||
            !item.TryGetProperty("snippet", out var snippet))
        {
            return null;
        }

        var resultTitle = snippet.TryGetProperty("title", out var titleElement)
            ? WebUtility.HtmlDecode(titleElement.GetString()) ?? string.Empty
            : string.Empty;
        var channel = snippet.TryGetProperty("channelTitle", out var channelElement)
            ? WebUtility.HtmlDecode(channelElement.GetString()) ?? string.Empty
            : string.Empty;

        if (!IsPossibleMatch(resultTitle, channel, artist, title))
        {
            if (seconds <= 0 || HasUnrequestedVariant(resultTitle, artist, title) ||
                !channel.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase)) return null;
            var sameTitle = Normalize(resultTitle) == Normalize(title);
            // A translated title requires an exact artist channel, a duration check and manual review.
            var primary = GetPrimaryArtist(artist).Transliterate();
            var translated = primary.Length >= 4 && Normalize(channel[..^8].Transliterate()) == Normalize(primary) &&
                !ContainsEquivalentPhrase(resultTitle, title);
            if (!sameTitle && !translated) return null;
            return (new YouTubeTrackMatch(videoIdElement.GetString()!, resultTitle, channel, true), sameTitle ? ReleaseCreditScore : 0);
        }

        var normalizedTitle = Normalize(resultTitle);
        var normalizedChannel = Normalize(channel);
        var exact = new YouTubePlaylistEntry("search", "", resultTitle, channel).Matches(artist, title);
        var score = exact ? 200 : 100;
        if (normalizedChannel.EndsWith("topic", StringComparison.Ordinal))
        {
            score += 20;
        }
        if (normalizedTitle.Contains("officialaudio", StringComparison.Ordinal))
        {
            score += 15;
        }
        else if (normalizedTitle.Contains("officialvideo", StringComparison.Ordinal) ||
                 normalizedTitle.Contains("officialmusicvideo", StringComparison.Ordinal))
        {
            score += 8;
        }

        if (ContainsEquivalentPhrase(channel, GetPrimaryArtist(artist)))
        {
            score += 5;
        }

        return (new YouTubeTrackMatch(videoIdElement.GetString()!, resultTitle, channel, !exact), score);
    }

    internal static bool HasReleaseCredit(JsonElement snippet, string artist, string title)
    {
        if (!snippet.TryGetProperty("description", out var description)) return false;
        return (description.GetString() ?? "").Split('\n').Any(line =>
        {
            var credits = line.Split('·', StringSplitOptions.TrimEntries);
            return credits.Length > 1 && Normalize(credits[0]) == Normalize(title) &&
                credits.Skip(1).Any(name => Normalize(name) == Normalize(artist));
        });
    }

    internal static bool IsPossibleMatch(string resultTitle, string channel, string artist, string title)
    {
        if (string.IsNullOrWhiteSpace(artist) || string.IsNullOrWhiteSpace(title) ||
            HasUnrequestedVariant(resultTitle, artist, title) || !ContainsEquivalentPhrase(resultTitle, title))
            return false;

        var primary = GetPrimaryArtist(artist);
        if (ContainsEquivalentPhrase(resultTitle, primary) || ContainsEquivalentPhrase(channel, primary)) return true;

        // A translated artist alias is only a suggestion, even on a Topic channel.
        if (!channel.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase) ||
            Normalize(resultTitle) != Normalize(title)) return false;
        var name = Normalize(primary.Transliterate());
        return name.Length >= 6 && Tokenize(channel[..^8].Transliterate()).Any(word =>
            Math.Abs(word.Length - name.Length) <= 1 && Consonants(word) == Consonants(name) &&
            Consonants(name).Length >= 4);
    }

    private static string Consonants(string name) => Regex.Replace(name, "[aeiouy]", "");

    private static string Normalize(string value) =>
        new(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    public static bool ContainsEquivalentPhrase(string candidate, string expected)
    {
        if (ContainsTokenSequence(Tokenize(candidate), Tokenize(expected)))
        {
            return true;
        }

        return ContainsTokenSequence(
            Tokenize(candidate.Transliterate()),
            Tokenize(expected.Transliterate()));
    }

    private static bool ContainsTokenSequence(IReadOnlyList<string> candidate, IReadOnlyList<string> expected)
    {
        if (expected.Count == 0 || candidate.Count < expected.Count)
        {
            return false;
        }

        for (var start = 0; start <= candidate.Count - expected.Count; start++)
        {
            var matches = true;
            for (var offset = 0; offset < expected.Count; offset++)
            {
                if (!string.Equals(candidate[start + offset], expected[offset], StringComparison.Ordinal))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return true;
            }
        }

        return false;
    }

    private static string GetPrimaryArtist(string artist)
    {
        var parts = Regex.Split(
            artist,
            @"\s+(?:feat(?:uring)?|ft)\.?\s+|\s*[,;&]\s*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return parts.FirstOrDefault()?.Trim() ?? artist.Trim();
    }

    private static bool HasUnrequestedVariant(string remoteTitle, string artist, string localTitle)
    {
        var remainingTokens = Tokenize(remoteTitle);
        RemoveTokens(remainingTokens, Tokenize(localTitle));
        RemoveTokens(remainingTokens, Tokenize(artist));

        return remainingTokens.Any(token => UnwantedVariantTokens.Contains(token));
    }

    private static List<string> Tokenize(string value) =>
        Regex.Matches(value.Normalize().ToLowerInvariant().Replace('ё', 'е'), @"[\p{L}\p{N}]+", RegexOptions.CultureInvariant)
            .Select(match => match.Value)
            .ToList();

    private static void RemoveTokens(List<string> source, IEnumerable<string> tokensToRemove)
    {
        foreach (var token in tokensToRemove)
        {
            var index = source.FindIndex(value => string.Equals(value, token, StringComparison.Ordinal));
            if (index >= 0)
            {
                source.RemoveAt(index);
            }
        }
    }

    private static readonly HashSet<string> UnwantedVariantTokens = new(StringComparer.Ordinal)
    {
        "reaction", "review", "реакция", "реакции", "разбор", "обзор", "урок", "tutorial", "podcast",
        "live",
        "concert",
        "acoustic",
        "remix",
        "cover",
        "karaoke",
        "instrumental",
        "nightcore",
        "slowed",
        "sped",
        "reverb",
        "rehearsal",
        "demo",
        "лайв",
        "живой",
        "живая",
        "живое",
        "концерт",
        "акустика",
        "акустический",
        "ремикс",
        "кавер",
        "инструментал"
    };
}
