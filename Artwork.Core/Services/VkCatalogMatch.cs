using System.Text;
using System.Text.RegularExpressions;
using Artwork.Core.Models;

namespace Artwork.Core.Services;

public record VkCandidate(string Title, string Artist, int Seconds, string Id);
public record VkSelection(VkCandidate? Choice, int Matches);

public static partial class VkCatalogMatch
{
    [GeneratedRegex(@"\s*(?:,|;|\s+(?:feat(?:uring)?|ft)\.?\s+)\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CreditSeparator();

    // Retain version words and digits. A remix with the same duration is still a different recording.
    private static string Normalize(string value) =>
        string.Concat(value.Normalize(NormalizationForm.FormKC).ToUpperInvariant().Replace('Ё', 'Е')
            .Where(char.IsLetterOrDigit));

    private static string[] Credits(string value) =>
        CreditSeparator().Split(value).Select(Normalize).Where(part => part.Length > 0).Order(StringComparer.Ordinal).ToArray();

    public static bool SameCredits(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right)) return false;
        var credits = Credits(left);
        return credits.Length > 0 && credits.SequenceEqual(Credits(right));
    }

    public static bool SameRecording(MotherlandTrack track, VkCandidate candidate) =>
        track.Available && !string.IsNullOrWhiteSpace(candidate.Id) && track.Id == candidate.Id &&
        Select(track, [candidate]).Choice != null;

    public static VkSelection Select(MotherlandTrack target, IEnumerable<VkCandidate> results)
    {
        var title = Normalize(target.Title);
        var credits = Credits(target.Artist);
        if (target.Seconds <= 0 || title.Length == 0 || credits.Length == 0) return new(null, 0);

        var candidates = results.Where(row => row.Seconds > 0 && Math.Abs(row.Seconds - target.Seconds) <= 3
                && Normalize(row.Title) == title && Credits(row.Artist).SequenceEqual(credits))
            .ToArray();
        if (candidates.Length == 0) return new(null, 0);
        var closest = candidates.Min(row => Math.Abs(row.Seconds - target.Seconds));
        var matches = candidates.Where(row => Math.Abs(row.Seconds - target.Seconds) == closest).ToArray();
        // VK may render the same recording in several blocks. Missing IDs cannot prove identity.
        if (matches.Length > 0 && (matches.Length == 1 ||
            (matches[0].Id.Length > 0 && matches.All(row => row.Id == matches[0].Id))))
            return new(matches[0], 1);
        return new(null, matches.Length);
    }
}
