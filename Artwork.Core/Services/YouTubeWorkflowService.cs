using Artwork.Core.Configuration;
using Artwork.Core.Models;
using Artwork.Models;

namespace Artwork.Core.Services;

public interface IYouTubeWorkflowService
{
    Task<IReadOnlyList<(string VideoId, string Title, string Channel)>> GetTracksAsync(
        AppSettings settings, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlaylistOption>> GetPlaylistsAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<YouTubeCandidateItem>> DiscoverAsync(
        AppSettings settings,
        IReadOnlyList<ScanResultItem> scanResults,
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
    public Task<IReadOnlyList<(string VideoId, string Title, string Channel)>> GetTracksAsync(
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

    public async Task<IReadOnlyList<YouTubeCandidateItem>> DiscoverAsync(
        AppSettings settings,
        IReadOnlyList<ScanResultItem> scanResults,
        IProgress<YouTubeProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Validate(settings);
        var youTube = CreateService(settings);
        progress?.Report(new YouTubeProgress(true, 0, "Loading the selected YouTube Music playlist..."));
        var playlistTracks = await youTube.GetPlaylistTracksAsync(cancellationToken);
        var playlistVideoIds = playlistTracks
            .Select(track => track.VideoId)
            .ToHashSet(StringComparer.Ordinal);

        var localTracks = scanResults
            .Where(row => !string.IsNullOrWhiteSpace(row.Artist) && !string.IsNullOrWhiteSpace(row.Title))
            .Select(row => (row.Filename, row.Artist, row.Title))
            .ToList();

        if (localTracks.Count == 0)
        {
            localTracks = await ReadLocalTracksAsync(settings, cancellationToken);
        }

        var tracksNotRecognizedInPlaylist = localTracks
            .Where(local => !playlistTracks.Any(remote => IsPlaylistMatch(local.Artist, local.Title, remote.Title, remote.Channel)))
            .ToList();
        var results = new List<YouTubeCandidateItem>();
        for (var index = 0; index < tracksNotRecognizedInPlaylist.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var local = tracksNotRecognizedInPlaylist[index];
            progress?.Report(new YouTubeProgress(
                false,
                Percent(index, tracksNotRecognizedInPlaylist.Count),
                $"Matching {index + 1}/{tracksNotRecognizedInPlaylist.Count}: {local.Filename}"));

            try
            {
                var rateLimitStatus = new Progress<string>(message =>
                    progress?.Report(new YouTubeProgress(
                        false,
                        Percent(index, tracksNotRecognizedInPlaylist.Count),
                        message)));
                var match = await youTube.FindTrackAsync(
                    local.Artist,
                    local.Title,
                    rateLimitStatus,
                    cancellationToken);
                if (match is not null && playlistVideoIds.Contains(match.VideoId))
                {
                    continue;
                }

                results.Add(new YouTubeCandidateItem
                {
                    IsSelected = match is not null,
                    File = local.Filename,
                    LocalArtist = local.Artist,
                    LocalTitle = local.Title,
                    RemoteArtist = match?.Channel ?? string.Empty,
                    RemoteTitle = match?.Title ?? string.Empty,
                    RemoteUri = match?.VideoId ?? string.Empty,
                    Status = match is null ? "Not found" : string.Empty
                });
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                results.Add(new YouTubeCandidateItem
                {
                    File = local.Filename,
                    LocalArtist = local.Artist,
                    LocalTitle = local.Title,
                    Status = $"Error: {exception.Message}"
                });
            }
        }

        progress?.Report(new YouTubeProgress(false, 100, $"Candidates not in playlist: {results.Count}."));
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

        progress?.Report(new YouTubeProgress(false, 0, $"Adding 0/{videoIds.Count} tracks..."));
        var itemProgress = new Progress<YouTubePlaylistAddProgress>(value =>
        {
            progress?.Report(new YouTubeProgress(
                false,
                Percent(value.Completed, value.Total),
                value.Message));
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
            $"Playlist update complete. Added: {added}. Already present: {alreadyPresent}. Failed: {failed}."));
        return results;
    }

    private static async Task<List<(string Filename, string Artist, string Title)>> ReadLocalTracksAsync(
        AppSettings settings,
        CancellationToken cancellationToken)
    {
        var metadata = new TrackMetadataService(settings.AlbumName, settings.FilenamePattern);
        var paths = await Task.Run(
            () => Directory.EnumerateFiles(settings.YouTubeFolder, "*.mp3", SearchOption.AllDirectories).ToList(),
            cancellationToken);
        var tracks = new List<(string Filename, string Artist, string Title)>();
        foreach (var path in paths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                TrackInfo track = await metadata.ExtractTrackInfoAsync(path);
                if (track.HasValidMetadata)
                {
                    tracks.Add((Path.GetFileName(path), track.Artist, track.Title));
                }
            }
            catch
            {
                // Discovery reports matching failures; unreadable local files are ignored here.
            }
        }

        return tracks;
    }

    private YouTubeService CreateService(AppSettings settings) => new(httpClient, settings);

    private static bool IsPlaylistMatch(string artist, string title, string remoteTitle, string remoteChannel)
    {
        var expectedArtist = Normalize(artist);
        var expectedTitle = Normalize(title);
        var combinedRemote = Normalize(remoteTitle + remoteChannel);
        return expectedArtist.Length > 0 && expectedTitle.Length > 0 &&
               combinedRemote.Contains(expectedArtist, StringComparison.Ordinal) &&
               combinedRemote.Contains(expectedTitle, StringComparison.Ordinal);
    }

    private static string Normalize(string value) =>
        new(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static int Percent(int completed, int total) =>
        total == 0 ? 100 : (int)Math.Round(completed * 100d / total);

    private static void Validate(AppSettings settings)
    {
        ValidateCredentials(settings);
        if (string.IsNullOrWhiteSpace(settings.YouTubeFolder) || !Directory.Exists(settings.YouTubeFolder))
        {
            throw new InvalidOperationException("YouTube Music source folder is invalid or does not exist.");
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
