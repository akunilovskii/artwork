using System.Diagnostics;
using System.IO;
using System.Windows;
using Artwork.Win.ViewModels;
using Microsoft.Web.WebView2.Core;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private YouTubePreview? _preview;

    private async void PreviewYouTube(SongItem song)
    {
        if (_preview != null || !song.CanPreview) return;
        var dialog = new YouTubePreview(song, (int)Model.Volume) { Owner = Window.GetWindow(this) };
        _preview = dialog;
        try
        {
            await System.Windows.Threading.Dispatcher.Yield();
            if (!IsLoaded) return;
            if (_localPlayer != null) SetLocalPlaying(false);
            else if (Browser?.CoreWebView2 is { } vk)
            {
                if (!vk.IsSuspended) await RunVkAsync(PauseScript);
                if (vk.IsDocumentPlayingAudio) vk.IsMuted = true;
            }
            if (IsLoaded) dialog.ShowDialog();
        }
        catch (InvalidOperationException) { Model.Status = "Не удалось открыть YouTube"; }
        finally
        {
            _preview = null;
            if (_localPlayer == null && Browser?.CoreWebView2 is { } core)
                core.IsMuted = Environment.GetCommandLineArgs().Contains("--preview");
        }
    }
}

public partial class YouTubePreview : Window
{
    private readonly string _videoId;
    private readonly int _volume;
    private bool _closed;

    internal YouTubePreview(SongItem song, int volume)
    {
        InitializeComponent();
        _videoId = song.VideoId!;
        _volume = Math.Clamp(volume, 0, 100);
        DataContext = Tuple.Create(song.RemoteTitle ?? song.Title, song.RemoteArtist ?? song.Artist);
        Loaded += LoadPlayer;
        Closed += (_, _) => { _closed = true; Player.Dispose(); };
    }

    private async void LoadPlayer(object sender, RoutedEventArgs e)
    {
        try
        {
            var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Artwork", "YouTubePreview");
            // The click happens in WPF, outside the player document. Only this dedicated profile autoplays.
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: profile,
                options: new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
            if (_closed) return;
            await Player.EnsureCoreWebView2Async(environment);
            if (_closed) return;
            var core = Player.CoreWebView2;
            core.IsMuted = Environment.GetCommandLineArgs().Contains("--preview");
            const string page = "https://io.github.akunilovskii.artwork/player";
            core.WebMessageReceived += (_, args) =>
            {
                if (!_closed && args.Source == page && args.WebMessageAsJson == "\"error\"") ShowFallback();
            };
            core.NewWindowRequested += (_, args) => { args.Handled = true; OpenVideo(); };
            core.NavigationCompleted += (_, args) =>
            {
                if (!args.IsSuccess && !_closed) ShowFallback();
            };
            var html = $$"""
                <!doctype html><html><head><meta name="referrer" content="strict-origin-when-cross-origin">
                <style>html,body,#player{margin:0;width:100%;height:100%;overflow:hidden;background:black}</style></head>
                <body><div id="player"></div>
                <script>
                let player, error;
                function onYouTubeIframeAPIReady() {
                  player = new YT.Player('player', {
                    videoId: '{{_videoId}}',
                    playerVars: {autoplay:0, playsinline:1, origin:location.origin},
                    events: {
                      onReady:e=>{e.target.setVolume({{_volume}});e.target.playVideo();},
                      onError:e=>{error=e.data;window.chrome.webview.postMessage("error");}
                    }
                  });
                }
                </script><script src="https://www.youtube.com/iframe_api" onerror="window.chrome.webview.postMessage('error')"></script></body></html>
                """;
            core.AddWebResourceRequestedFilter(page, CoreWebView2WebResourceContext.Document);
            core.WebResourceRequested += (_, args) =>
            {
                if (args.Request.Uri == page)
                    args.Response = environment.CreateWebResourceResponse(
                        new MemoryStream(System.Text.Encoding.UTF8.GetBytes(html)), 200, "OK", "Content-Type: text/html; charset=utf-8");
            };
            Player.Visibility = Visibility.Visible;
            core.Navigate(page);
        }
        catch (Exception) { if (!_closed) ShowFallback(); }
    }

    private void ShowFallback()
    {
        Player.Visibility = Visibility.Hidden;
        Notice.Text = "Плеер недоступен. Открой запись на YouTube.";
    }

    private void OpenBrowser(object sender, RoutedEventArgs e) => OpenVideo();

    private void OpenVideo()
    {
        try
        {
            Process.Start(new ProcessStartInfo($"https://www.youtube.com/watch?v={_videoId}") { UseShellExecute = true });
            Close();
        }
        catch (System.ComponentModel.Win32Exception) { ShowFallback(); }
    }

    internal async Task<object> StateAsync()
    {
        if (Player.CoreWebView2 is not { } core) return new { open = true, ready = false };
        var state = await core.ExecuteScriptAsync("({time:player?.getCurrentTime?.(),volume:player?.getVolume?.(),playing:player?.getPlayerState?.()===1,error})");
        return new { open = true, state, muted = core.IsMuted };
    }
}
