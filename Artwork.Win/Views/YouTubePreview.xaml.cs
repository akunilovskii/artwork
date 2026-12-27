using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Artwork.Win.ViewModels;
using Microsoft.Web.WebView2.Core;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private YouTubePreview? _preview;

    private async void PreviewYouTube(SongItem song)
    {
        if (!song.CanPreview || FindChild<LibraryView>(SectionContent) is not { IsVisible: true } library) return;
        _preview?.Close();
        var preview = new YouTubePreview(song, (int)Model.Volume);
        _preview = preview;
        preview.TransportChanged += UpdateTaskbar;
        UpdateTaskbar();
        void LibraryVisibilityChanged(object sender, DependencyPropertyChangedEventArgs args)
        {
            if (!library.IsVisible) preview.Close();
        }
        library.IsVisibleChanged += LibraryVisibilityChanged;
        preview.Closed += () =>
        {
            if (_preview != preview) return;
            _preview = null;
            preview.TransportChanged -= UpdateTaskbar;
            UpdateTaskbar();
            library.IsVisibleChanged -= LibraryVisibilityChanged;
            PreviewDock.Content = null;
            if (_localPlayer == null && Browser?.CoreWebView2 is { } core)
                core.IsMuted = Environment.GetCommandLineArgs().Contains("--preview");
        };
        try
        {
            if (_localPlayer != null) SetLocalPlaying(false);
            else if (Browser?.CoreWebView2 is { } vk)
            {
                if (!vk.IsSuspended) await RunVkAsync(PauseScript);
                if (_preview != preview) return;
                if (vk.IsDocumentPlayingAudio) vk.IsMuted = true;
            }
            if (!library.IsVisible || _preview != preview)
            {
                preview.Close();
                return;
            }
            PreviewDock.Content = preview;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            preview.Close();
            Model.Status = "Не удалось открыть YouTube";
        }
    }
}

public partial class YouTubePreview : UserControl
{
    private readonly string _videoId;
    private int _volume;
    private bool _ready;
    private bool _closed;

    internal YouTubePreview(SongItem song, int volume)
    {
        InitializeComponent();
        _videoId = song.VideoId!;
        _volume = Math.Clamp(volume, 0, 100);
        Loaded += LoadPlayer;
        IsVisibleChanged += (_, _) => { if (!IsVisible) Close(); };
        Unloaded += (_, _) => Close();
    }

    internal event Action? Closed;
    internal event Action? TransportChanged;
    internal bool Ready => _ready && !_closed;
    internal bool Playing { get; private set; }

    internal void Transport(bool restart)
    {
        if (!Ready) return;
        try { Player.CoreWebView2?.PostWebMessageAsString(restart ? "restart" : "toggle"); }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException) { ShowFallback(); }
    }

    internal void SetVolume(int volume)
    {
        _volume = Math.Clamp(volume, 0, 100);
        if (_closed || !_ready || Player.CoreWebView2 is not { } core) return;
        try { core.PostWebMessageAsJson(_volume.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            ShowFallback();
        }
    }

    private void FitVideo(object sender, SizeChangedEventArgs e)
    {
        // Keep a 360 x 203 CSS viewport as the WPF panel scales.
        if (!_closed && e.NewSize.Height > 0) Player.ZoomFactor = Math.Min(e.NewSize.Width / 360, e.NewSize.Height / 203);
    }

    private void ScrollPreviewVolume(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        var slider = (Slider)sender;
        slider.SetCurrentValue(Slider.ValueProperty, Math.Clamp(slider.Value + 2 * Math.Sign(e.Delta), 0, 100));
        e.Handled = true;
    }

    private void Dismiss(object sender, RoutedEventArgs e) => Close();

    internal void Close()
    {
        if (_closed) return;
        _closed = true;
        Player.Dispose();
        Closed?.Invoke();
    }

    private async void LoadPlayer(object sender, RoutedEventArgs e)
    {
        Loaded -= LoadPlayer;
        if (_closed) return;
        try
        {
            var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Artwork", "YouTubePreview");
            // The click happens in WPF, outside the player document. Only this dedicated profile autoplays.
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: profile,
                options: new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
            if (_closed) return;
            Player.Visibility = Visibility.Visible;
            Player.UpdateLayout();
            await Player.EnsureCoreWebView2Async(environment);
            if (_closed) return;
            var core = Player.CoreWebView2;
            core.Settings.IsZoomControlEnabled = false;
            core.IsMuted = Environment.GetCommandLineArgs().Contains("--preview");
            const string page = "https://io.github.akunilovskii.artwork/player";
            core.WebMessageReceived += (_, args) =>
            {
                if (_closed || args.Source != page) return;
                if (args.WebMessageAsJson == "\"error\"") ShowFallback();
                else if (args.WebMessageAsJson == "\"ready\"")
                {
                    _ready = true;
                    SetVolume(_volume);
                    TransportChanged?.Invoke();
                }
                else if (args.WebMessageAsJson is "true" or "false")
                {
                    Playing = args.WebMessageAsJson == "true";
                    TransportChanged?.Invoke();
                }
            };
            core.NewWindowRequested += (_, args) => { args.Handled = true; Dispatcher.InvokeAsync(() => { if (!_closed) OpenVideo(); }); };
            core.NavigationCompleted += (_, args) =>
            {
                if (!args.IsSuccess && !_closed) ShowFallback();
            };
            var html = $$"""
                <!doctype html><html><head><meta name="referrer" content="strict-origin-when-cross-origin">
                <style>html,body,#player{margin:0;width:100%;height:100%;overflow:hidden;background:black}</style></head>
                <body><div id="player"></div>
                <script>
                let player, error, started = false;
                window.chrome.webview.addEventListener('message', ({data}) => {
                  if (data === 'toggle') {
                    if (player.getPlayerState() === 1) player.pauseVideo(); else player.playVideo();
                    return;
                  }
                  if (data === 'restart') { player.seekTo(0, true); player.playVideo(); return; }
                  if (!Number.isInteger(data)) return;
                  player.setVolume(data);
                  if (data > 0 && player.isMuted()) player.unMute();
                  if (!started) {
                    started = true;
                    player.playVideo();
                  }
                });
                function onYouTubeIframeAPIReady() {
                  player = new YT.Player('player', {
                    videoId: '{{_videoId}}',
                    playerVars: {autoplay:0, playsinline:1, origin:location.origin},
                    events: {
                      onReady:()=>window.chrome.webview.postMessage("ready"),
                      onStateChange:e=>window.chrome.webview.postMessage(e.data === 1),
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
            core.Navigate(page);
        }
        catch (Exception) { if (!_closed) ShowFallback(); }
    }

    private void ShowFallback()
    {
        _ready = false;
        TransportChanged?.Invoke();
        Player.Visibility = Visibility.Hidden;
        Fallback.Visibility = Visibility.Visible;
    }

    private void OpenBrowser(object sender, RoutedEventArgs e) => OpenVideo();

    private void OpenVideo()
    {
        if (OpenExternal(_videoId)) Close();
        else ShowFallback();
    }

    internal static bool OpenExternal(string videoId)
    {
        try
        {
            Process.Start(new ProcessStartInfo($"https://www.youtube.com/watch?v={videoId}") { UseShellExecute = true });
            return true;
        }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }

    internal async Task<object> StateAsync()
    {
        if (Player.CoreWebView2 is not { } core) return new { open = true, ready = false };
        var state = await core.ExecuteScriptAsync("({viewport:[innerWidth,innerHeight],time:player?.getCurrentTime?.(),volume:player?.getVolume?.(),playing:player?.getPlayerState?.()===1,error})");
        return new { open = true, embedded = IsVisible, width = Player.ActualWidth, height = Player.ActualHeight, state, muted = core.IsMuted };
    }
}
