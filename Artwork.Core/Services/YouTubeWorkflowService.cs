using Artwork.Core.Configuration;
using Artwork.Core.Models;

namespace Artwork.Core.Services;

public interface IYouTubeWorkflowService
{
    Task RemoveEntryAsync(AppSettings settings, YouTubePlaylistEntry entry, CancellationToken token);

    Task<IReadOnlyList<YouTubePlaylistEntry>> GetTracksAsync(
        AppSettings settings, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlaylistOption>> GetPlaylistsAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default);

    Task SortAsync(AppSettings settings, IReadOnlyList<string> order, CancellationToken token = default);

    Task<IReadOnlyList<YouTubeCandidateItem>> DiscoverAsync(
        AppSettings settings,
        IReadOnlyList<(string Filename, string Artist, string Title)> pending,
        IProgress<YouTubeProgress>? progress = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<YouTubePlaylistAddResult>> AddSelectedAsync(
        AppSettings settings,
        IReadOnlyList<YouTubeCandidateItem> candidates,
        IProgress<YouTubeProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed class YouTubeWorkflowService(HttpClient httpClient) : IYouTubeWorkflowService
{
    public Task RemoveEntryAsync(AppSettings settings, YouTubePlaylistEntry entry, CancellationToken token)
    {
        ValidateCredentials(settings);
        return CreateService(settings).RemoveEntryAsync(entry, token);
    }

    public Task<IReadOnlyList<YouTubePlaylistEntry>> GetTracksAsync(
        AppSettings settings, CancellationToken cancellationToken)
    {
        ValidateCredentials(settings);
        return CreateService(settings).GetPlaylistTracksAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PlaylistOption>> GetPlaylistsAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default)
    {
        ValidateCredentials(settings);
        var playlists = await CreateService(settings).GetUserPlaylistsAsync(cancellationToken);
        return playlists.Select(item => new PlaylistOption(item.Id, item.Name)).ToList();
    }

    public Task SortAsync(AppSettings settings, IReadOnlyList<string> order, CancellationToken token = default)
    {
        Validate(settings);
        return CreateService(settings).SortPlaylistAsync(order, token);
    }

    public async Task<IReadOnlyList<YouTubeCandidateItem>> DiscoverAsync(
        AppSettings settings,
        IReadOnlyList<(string Filename, string Artist, string Title)> pending,
        IProgress<YouTubeProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Validate(settings);
        var youTube = CreateService(settings);
        var results = new List<YouTubeCandidateItem>();
        for (var index = 0; index < pending.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var local = pending[index];
            progress?.Report(new YouTubeProgress(
                false,
                Percent(index, pending.Count),
                $"Поиск {index + 1} из {pending.Count}"));

            try
            {
                var rateLimitStatus = new Progress<string>(message =>
                    progress?.Report(new YouTubeProgress(
                        false,
                        Percent(index, pending.Count),
                        message)));
                var match = await youTube.FindTrackAsync(
                    local.Artist,
                    local.Title,
                    rateLimitStatus,
                    cancellationToken);
                results.Add(new YouTubeCandidateItem
                {
                    IsSelected = match is { NeedsReview: false },
                    NeedsReview = match?.NeedsReview == true,
                    File = local.Filename,
                    LocalArtist = local.Artist,
                    LocalTitle = local.Title,
                    RemoteArtist = match?.Channel ?? string.Empty,
                    RemoteTitle = match?.Title ?? string.Empty,
                    RemoteUri = match?.VideoId ?? string.Empty,
                    Status = match is null ? "Не найдено" : string.Empty
                });
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                results.Add(new YouTubeCandidateItem
                {
                    File = local.Filename,
                    LocalArtist = local.Artist,
                    LocalTitle = local.Title,
                    Status = "Ошибка поиска"
                });
            }
        }

        progress?.Report(new YouTubeProgress(false, 100, $"Поиск завершён"));
        return results;
    }

    public async Task<IReadOnlyList<YouTubePlaylistAddResult>> AddSelectedAsync(
        AppSettings settings,
        IReadOnlyList<YouTubeCandidateItem> candidates,
        IProgress<YouTubeProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Validate(settings);
        var videoIds = candidates
            .Where(item => item.IsSelected && item.CanSelect)
            .Select(item => item.RemoteUri)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (videoIds.Count == 0)
        {
            throw new InvalidOperationException("No rows selected.");
        }

        progress?.Report(new YouTubeProgress(false, 0, $"Добавляем треки…"));
        var itemProgress = new Progress<YouTubePlaylistAddProgress>(value =>
        {
            progress?.Report(new YouTubeProgress(
                false,
                Percent(value.Completed, value.Total),
                $"Добавляем {value.Completed} из {value.Total}"));
        });
        var results = await CreateService(settings).AddVideoIdsToPlaylistAsync(videoIds, itemProgress, cancellationToken);
        foreach (var candidate in candidates.Where(item => item.IsSelected && item.CanSelect))
        {
            var result = results.FirstOrDefault(item => string.Equals(item.VideoId, candidate.RemoteUri, StringComparison.Ordinal));
            candidate.Status = result?.Outcome switch
            {
                YouTubePlaylistAddOutcome.Added => "Added",
                YouTubePlaylistAddOutcome.AlreadyPresent => "Already present",
                YouTubePlaylistAddOutcome.Failed => $"Error: {result.Error}",
                _ => "Error: No result was returned."
            };
        }

        var added = results.Count(item => item.Outcome == YouTubePlaylistAddOutcome.Added);
        var alreadyPresent = results.Count(item => item.Outcome == YouTubePlaylistAddOutcome.AlreadyPresent);
        var failed = results.Count(item => item.Outcome == YouTubePlaylistAddOutcome.Failed);
        progress?.Report(new YouTubeProgress(
            false,
            100,
            $"Добавлено {added}, уже в плейлисте {alreadyPresent}, ошибок {failed}"));
        return results;
    }

    private YouTubeService CreateService(AppSettings settings) => new(httpClient, settings);

    private static int Percent(int completed, int total) =>
        total == 0 ? 100 : (int)Math.Round(completed * 100d / total);

    private static void Validate(AppSettings settings)
    {
        ValidateCredentials(settings);
        if (string.IsNullOrWhiteSpace(settings.MusicFolder) || !Directory.Exists(settings.MusicFolder))
        {
            throw new InvalidOperationException("music folder is invalid or does not exist.");
        }

        if (string.IsNullOrWhiteSpace(settings.YouTubePlaylistId))
        {
            throw new InvalidOperationException("Select a YouTube Music playlist first.");
        }
    }

    private static void ValidateCredentials(AppSettings settings)
    {
        if (!settings.YouTubeEnabled ||
            string.IsNullOrWhiteSpace(settings.YouTubeClientId) ||
            string.IsNullOrWhiteSpace(settings.YouTubeClientSecret) ||
            string.IsNullOrWhiteSpace(settings.YouTubeRefreshToken))
        {
            throw new InvalidOperationException("Configure, authorize, and enable YouTube Music first.");
        }
    }
}
