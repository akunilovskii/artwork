using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private MediaPlayer? _localPlayer;
    private SongItem[] _localQueue = [];
    private int _localIndex;
    private bool _localPlaying;
    private TimeSpan _nextPositionUpdate;

    private void StartLibrary(SongItem song)
    {
        if (Window.GetWindow(this)?.DataContext is not MainWindowViewModel shell) return;
        var queue = shell.YouTube.DisplaySongs.Visible.Where(item => item.LocalPath != null).ToArray();
        var index = Array.IndexOf(queue, song);
        if (index < 0) return;
        _localQueue = queue;
        PlayFile(index);
    }

    private async void PlayFile(int index, double? resume = null)
    {
        _preview?.Close();
        var song = _localQueue[index];
        if (song.LocalPath == null || !File.Exists(song.LocalPath))
        {
            Model.Status = "Файл недоступен. Обнови медиатеку.";
            return;
        }
        using var work = Operation("Открываем файл…");
        _pendingResume = _seekWhenReady = null;
        _localResume = resume;
        ReleaseLocal();
        _localIndex = index;
        Model.LocalSong = song;
        if (Window.GetWindow(this)?.DataContext is MainWindowViewModel shell)
            shell.YouTube.DisplaySongs.Current = song;
        _playRevision++;
        _searchReady?.TrySetCanceled();
        _playStart?.TrySetCanceled();
        _requested = null;
        Model.PlaybackKey = null;
        ResetCover();
        if (song.Cover is BitmapSource thumbnail) CoverImage.Source = thumbnail;
        UpdatePosition(0, 0);
        var player = new MediaPlayer { Volume = Model.Volume / 100d };
        _localPlayer = player;
        player.MediaOpened += LocalOpened;
        player.MediaEnded += LocalEnded;
        player.MediaFailed += LocalFailed;
        if (Browser?.CoreWebView2 is { } vk)
        {
            vk.IsMuted = true;
            try { if (!vk.IsSuspended) await RunVkAsync(PauseScript); }
            catch (InvalidOperationException) { }
        }
        if (_localPlayer != player) return;
        try
        {
            player.Open(new Uri(song.LocalPath, UriKind.Absolute));
            SetLocalPlaying(resume == null);
            if (song.Cover == null) return;
            var cover = await Task.Run(() => ReadLocalCover(song.LocalPath));
            if (_localPlayer == player && cover != null) CoverImage.Source = cover;
        }
        catch (Exception)
        {
            if (_localPlayer == player) LocalFailed(player, null);
        }
    }

    private static BitmapSource? ReadLocalCover(string path)
    {
        try
        {
            using var file = TagLib.File.Create(path);
            if (file.Tag.Pictures.FirstOrDefault() is not { } picture) return null;
            using var stream = new MemoryStream(picture.Data.Data);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 512;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception) { return null; }
    }

    private void LocalOpened(object? sender, EventArgs e)
    {
        if (sender != _localPlayer || _localPlayer == null) return;
        if (_localResume is double seconds && _localPlayer.NaturalDuration.HasTimeSpan)
        {
            _localResume = null;
            _localPlayer.Position = TimeSpan.FromSeconds(Math.Clamp(seconds, 0, _localPlayer.NaturalDuration.TimeSpan.TotalSeconds));
        }
        RenderLocalTime(sender, e);
    }

    private void LocalFailed(object? sender, ExceptionEventArgs? e)
    {
        if (_localPlayer != sender) return;
        StopLibrary();
        Model.Status = "Не удалось открыть аудиофайл.";
    }

    private void LocalEnded(object? sender, EventArgs e)
    {
        if (sender != _localPlayer) return;
        SetLocalPlaying(false);
        if (_localIndex + 1 < _localQueue.Length) LocalTransport("next");
        else if (_localPlayer != null)
        {
            _localPlayer.Position = TimeSpan.Zero;
            RenderLocalTime(sender, e);
        }
    }

    private void LocalTransport(string action)
    {
        if (_localPlayer == null) return;
        if (action == "stop") { StopLibrary(); return; }
        if (action == "toggle")
        {
            SetLocalPlaying(!_localPlaying);
            return;
        }
        int step = action == "back" ? -1 : 1;
        for (int i = _localIndex + step; i >= 0 && i < _localQueue.Length; i += step)
        {
            if (!File.Exists(_localQueue[i].LocalPath)) continue;
            PlayFile(i);
            return;
        }
        Model.Status = step < 0 ? "Начало очереди" : "Конец очереди";
    }

    private void SetLocalPlaying(bool playing)
    {
        _localPlaying = playing;
        PlayButton.Tag = playing ? "playing" : null;
        UpdateTaskbar();
        CompositionTarget.Rendering -= RenderLocalTime;
        if (playing)
        {
            _preview?.Close();
            _nextPositionUpdate = TimeSpan.Zero;
            _localPlayer?.Play();
            CompositionTarget.Rendering += RenderLocalTime;
        }
        else _localPlayer?.Pause();
    }

    private void RenderLocalTime(object? sender, EventArgs e)
    {
        if (!IsVisible) return;
        if (e is RenderingEventArgs frame)
        {
            if (frame.RenderingTime < _nextPositionUpdate) return;
            _nextPositionUpdate = frame.RenderingTime + TimeSpan.FromMilliseconds(90);
        }
        if (_localPlayer is not { NaturalDuration.HasTimeSpan: true } player) return;
        var position = player.Position.TotalSeconds;
        if (!Timeline.IsEnabled || Math.Abs(position - Timeline.Value) >= .1 || sender == player)
            UpdatePosition(position, player.NaturalDuration.TimeSpan.TotalSeconds);
    }

    private void ReleaseLocal()
    {
        if (_localPlayer is not { } player) return;
        SetLocalPlaying(false);
        player.MediaOpened -= LocalOpened;
        player.MediaEnded -= LocalEnded;
        player.MediaFailed -= LocalFailed;
        player.Close();
        _localPlayer = null;
    }

    private void StopLibrary()
    {
        ReleaseLocal();
        _localQueue = [];
        Model.LocalSong = null;
        if (Window.GetWindow(this)?.DataContext is MainWindowViewModel shell)
            shell.YouTube.DisplaySongs.Current = null;
        if (Browser?.CoreWebView2 is { } vk) vk.IsMuted = Environment.GetCommandLineArgs().Contains("--preview");
        UpdatePosition(0, 0);
        _ = RequestCoverAsync();
    }
}
