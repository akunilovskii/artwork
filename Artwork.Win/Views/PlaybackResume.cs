using System.IO;
using System.Text.Json;
using Artwork.Core.Configuration;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private PlaybackBookmark? _pendingResume;
    private PlaybackBookmark? _seekWhenReady;
    private double? _localResume;

    internal void CapturePlayback(AppSettings settings)
    {
        if (Model.LocalSong is { LocalPath: { } path } song && _localPlayer is { } player)
            settings.Playback = new(Path.GetFileName(path), null, song.Artist, song.Title,
                _localResume ?? player.Position.TotalSeconds, Timeline.Maximum);
        else if ((_pendingResume ?? _seekWhenReady) is { } pending)
            settings.Playback = pending;
        else if (_requested is { } track && Timeline.IsEnabled)
            settings.Playback = new(null, track.Key, track.Artist, track.Title, Timeline.Value, Timeline.Maximum);
    }

    private async Task RestorePlaybackAsync()
    {
        if (Model.Preferences.Playback is not { } bookmark) return;
        _pendingResume = bookmark;
        if (bookmark.VkKey != null)
        {
            RestoreVkSelection();
            return;
        }
        if (string.IsNullOrEmpty(bookmark.Filename)) return;
        using var work = Operation("Восстанавливаем трек…");
        var folder = Model.MusicFolder;
        try
        {
            var queue = await Task.Run(() => new FolderSongs().ReadFolder(folder, CancellationToken.None));
            if (!IsLoaded || _pendingResume != bookmark || folder != Model.MusicFolder) return;
            int index = Array.FindIndex(queue, song =>
                string.Equals(Path.GetFileName(song.LocalPath), bookmark.Filename, StringComparison.OrdinalIgnoreCase)
                && song.Artist == bookmark.Artist && song.Title == bookmark.Title);
            if (index >= 0)
            {
                _localQueue = queue;
                PlayFile(index, bookmark.Seconds);
                return;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        if (_pendingResume == bookmark) Model.Status = "Последний трек недоступен в папке музыки.";
    }

    private void RestoreVkSelection()
    {
        if (_pendingResume is not { VkKey: { } key } bookmark) return;
        var row = Model.PlaybackRow(key);
        if (row == null && !key.StartsWith("ya:", StringComparison.Ordinal))
        {
            var matches = Model.Songs.Values.Where(song => song.Track.Artist == bookmark.Artist &&
                song.Track.Title == bookmark.Title && Math.Abs(song.Track.Seconds - bookmark.Duration) <= 3).Take(2).ToList();
            if (matches.Count != 1) return;
            key = matches[0].Track.Key;
            row = Model.PlaybackRow(key);
            _pendingResume = bookmark with { VkKey = key };
        }
        if (row?.Available != true) return;
        Model.PlaybackKey = key;
        Model.Selected = row;
        UpdatePosition(bookmark.Seconds, bookmark.Duration);
    }

    private async Task ApplyPositionAsync(double position, double duration)
    {
        if (_pendingResume?.VkKey != null) return;
        if (_seekWhenReady is { } bookmark)
        {
            if (duration <= 0) return;
            _seekWhenReady = null;
            if (bookmark.VkKey == _requested?.Key && Math.Abs(bookmark.Duration - duration) < 2)
            {
                try
                {
                    var result = await RunVkAsync($"window.artworkSeek?.({JsonSerializer.Serialize(bookmark.Seconds)})");
                    if (result == "true") return;
                }
                catch (InvalidOperationException) { return; }
            }
        }
        UpdatePosition(position, duration);
    }
}
