using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private CancellationTokenSource? _coverRequest;
    private string? _coverKey;
    private int _coverWidth;
    private byte[]? _coverBytes;
    private BitmapSource? _vkCover;
    private CancellationTokenSource? _panelRequest;
    private readonly Dictionary<string, BitmapSource> _panelCovers = [];
    private static readonly HttpClient Catalog = new(new HttpClientHandler { AllowAutoRedirect = false, MaxConnectionsPerServer = 2 })
    {
        Timeout = TimeSpan.FromSeconds(7), MaxResponseContentBufferSize = 5_000_000
    };
    private static readonly Artwork.Core.Services.ArtworkLookupService Lookup = new(Catalog);

    private async void OnSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MotherlandViewModel.MusicFolder))
        {
            if (Model.LocalSong != null) StopLibrary();
            WatchMusic(Model);
        }
        if (e.PropertyName == nameof(MotherlandViewModel.NowPlaying)) UpdateTaskbar();
        if (e.PropertyName == nameof(MotherlandViewModel.Selected)) await RequestCoverAsync();
        if (e.PropertyName == nameof(MotherlandViewModel.VisibleRows)) await LoadThumbnailsAsync();
    }

    private void ResetCover()
    {
        _coverRequest?.Cancel();
        _coverRequest = null;
        _panelRequest?.Cancel();
        _vkCover = null;
        _coverKey = null;
        _coverWidth = 0;
        _coverBytes = null;
        CoverImage.SetResourceReference(System.Windows.Controls.Image.SourceProperty, "CompactDisc");
    }

    private async Task RequestCoverAsync()
    {
        if (DataContext is not MotherlandViewModel model) return;
        if (model.LocalSong != null) return;
        var row = model.Selected;
        if (row?.Key != _coverKey) ResetCover();
        if (row == null || Browser?.CoreWebView2 == null) return;
        _coverKey = row.Key;
        var request = JsonSerializer.Serialize(new { key = row.Key, title = row.Title, artist = row.Artist });
        try { await RunVkAsync($"window.artworkShowCover?.({request})"); }
        catch (InvalidOperationException) { }
    }

    private HttpClient? _artClient;
    private readonly Dictionary<string, BitmapSource> _thumbnails = [];
    private CancellationTokenSource? _pageArtwork;

    private HttpClient CreateArtClient()
    {
        var handler = new HttpClientHandler
        {
            UseProxy = _proxy != null, AllowAutoRedirect = false, MaxConnectionsPerServer = 4
        };
        if (_proxy != null) handler.Proxy = new WebProxy("http://127.0.0.1:" + _proxy.Port);
        var client = new HttpClient(handler) { MaxResponseContentBufferSize = 5_000_000, Timeout = TimeSpan.FromSeconds(12) };
        client.DefaultRequestHeaders.Referrer = new Uri("https://vk.ru/");
        return client;
    }

    private void StopThumbnails()
    {
        _pageArtwork?.Cancel();
        _artClient?.Dispose();
        _artClient = null;
        _thumbnails.Clear();
    }

    private async Task LoadThumbnailsAsync()
    {
        _pageArtwork?.Cancel();
        if (DataContext is not MotherlandViewModel model) return;
        ApplyThumbnails(model.VisibleRows);
        if (_idleState == "released" && model.VisibleRows.Any(row => row.Thumbnail == null))
        {
            await RestoreBrowserAsync(model.RequiredRows(model.VisibleRows));
            return;
        }
        if (_artClient == null || Browser?.CoreWebView2 == null || _onlineRows == 0) return;
        int needed = model.RequiredRows(model.VisibleRows);
        if (needed > _onlineRows && model.VisibleRows.Any(row => row.Thumbnail == null) &&
            _playlistLoad == null && _pendingPage == null)
        {
            await EnsureOnlineAsync(needed, "Загружаем страницу VK…");
            return;
        }
        using var page = new CancellationTokenSource();
        _pageArtwork = page;
        try
        {
            var rows = model.VisibleRows.ToArray();
            var keys = JsonSerializer.Serialize(rows.Select(r => r.Key));
            var json = await RunVkAsync($"{keys}.map(key => window.artworkCovers?.get(key) ?? null)");
            if (page.IsCancellationRequested || JsonSerializer.Deserialize<string?[]>(json) is not { } urls) return;
            using var slots = new SemaphoreSlim(5);
            await Task.WhenAll(rows.Zip(urls).Select(async pair =>
            {
                var (row, url) = pair;
                if (url == null) return;
                if (!_thumbnails.TryGetValue(url, out var image))
                {
                    await slots.WaitAsync(page.Token);
                    try { image = (await FetchImageAsync(url, 96, page.Token))?.Image; }
                    finally { slots.Release(); }
                    if (image == null || page.IsCancellationRequested) return;
                    if (_thumbnails.Count >= 300) _thumbnails.Remove(_thumbnails.Keys.First());
                    _thumbnails[url] = image;
                }
                if (page.IsCancellationRequested) return;
                if (_recentCovers.Count >= 250) _recentCovers.Remove(_recentCovers.Keys.First());
                _recentCovers[row.Key] = row.Thumbnail = image;
            }));
            if (!page.IsCancellationRequested) await SaveThumbnailsAsync(rows);
        }
        catch (Exception ex) when (ex is OperationCanceledException or InvalidOperationException or JsonException) { }
        finally { if (_pageArtwork == page) _pageArtwork = null; }
    }

    private static readonly string[] CoverHosts = [".vkuserphoto.ru", ".userapi.com", ".vk-cdn.net", ".vk.com", ".vk.ru", ".vkuseraudio.net", ".vkuseraudio.ru"];

    private async Task<(BitmapSource Image, int Width, byte[] Bytes)?> FetchImageAsync(string? source, int maxWidth, CancellationToken token)
    {
        if (_artClient == null || !Uri.TryCreate(source, UriKind.Absolute, out var uri) ||
            uri.Scheme != "https" || !uri.IsDefaultPort ||
            !CoverHosts
                .Any(suffix => uri.IdnHost.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))) return null;
        return await DownloadImageAsync(_artClient, uri, maxWidth, token);
    }

    private static async Task<(BitmapSource Image, int Width, byte[] Bytes)?> DownloadImageAsync(
        HttpClient client, Uri uri, int maxWidth, CancellationToken token)
    {
        try
        {
            var bytes = await client.GetByteArrayAsync(uri, token).ConfigureAwait(false);
            using var stream = new MemoryStream(bytes);
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            var width = frame.PixelWidth;
            stream.Position = 0;
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = Math.Min(maxWidth, width);
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return (bitmap, width, bytes);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or NotSupportedException or ArgumentException
            or FormatException or OperationCanceledException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    private async Task<byte[]?> ExportCoverAsync(PlayerRow row)
    {
        // Capture only artwork associated with this track, even if playback advances mid-export.
        var thumbnail = row.Thumbnail;
        var image = row.Key == _coverKey ? _vkCover : null;
        var original = image == null ? null : _coverBytes;
        if (image == null && Browser?.CoreWebView2 != null)
        {
            try
            {
                var key = JsonSerializer.Serialize(row.Key);
                var json = await RunVkAsync($"window.artworkCovers?.get({key}) ?? null");
                var source = JsonSerializer.Deserialize<string>(json);
                if (await FetchImageAsync(source, 600, CancellationToken.None) is { } cover)
                {
                    image = cover.Image;
                    original = cover.Bytes;
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException) { }
        }

        if (original is [0xff, 0xd8, 0xff, ..] or [137, 80, 78, 71, 13, 10, 26, 10, ..]) return original;
        image ??= thumbnail;
        if (image == null) return null;
        using var buffer = new MemoryStream();
        var encoder = new JpegBitmapEncoder { QualityLevel = 95 };
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(buffer);
        return buffer.ToArray();
    }

    private async Task DisplayCoverAsync(string? key, JsonElement covers)
    {
        if (key == null || key != _coverKey || covers.GetArrayLength() == 0) return;
        _coverRequest?.Cancel();
        using var request = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        _coverRequest = request;
        try
        {
            foreach (var item in covers.EnumerateArray().Take(6))
            {
                if (item.ValueKind != JsonValueKind.String) continue;
                var result = await FetchImageAsync(item.GetString(), 600, request.Token);
                if (request.IsCancellationRequested || key != _coverKey) return;
                if (result is not { } cover || cover.Width < _coverWidth) continue;
                _vkCover = cover.Image;
                _coverWidth = cover.Width;
                _coverBytes = cover.Bytes;
                RefreshPanelCover();
                return;
            }
        }
        finally { if (_coverRequest == request) _coverRequest = null; }
    }

    internal async void RefreshPanelCover()
    {
        _panelRequest?.Cancel();
        if (_vkCover is not { } reference || Model.LocalSong != null || Model.Selected is not { } row ||
            row.Key != _coverKey) return;
        if (System.Windows.Window.GetWindow(this) is not MainWindow { Look.Archive: false } ||
            _coverWidth >= 480 || row.Track.Seconds <= 0)
        {
            CoverImage.Source = reference;
            return;
        }
        if (_panelCovers.TryGetValue(row.Key, out var cached))
        {
            CoverImage.Source = cached;
            return;
        }

        CoverImage.Source = reference;
        using var request = new CancellationTokenSource();
        _panelRequest = request;
        try
        {
            await Task.Delay(450, request.Token);
            var image = await FindPanelCoverAsync(row.Artist, row.Title, row.Track.Seconds, reference, request.Token);
            if (image == null || request.IsCancellationRequested || _vkCover != reference || row.Key != _coverKey) return;
            if (_panelCovers.Count >= 8) _panelCovers.Remove(_panelCovers.Keys.First());
            _panelCovers[row.Key] = image;
            CoverImage.Source = image;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException or
            JsonException or InvalidOperationException or NotSupportedException or ArgumentException or
            FormatException or System.Runtime.InteropServices.COMException)
        {
            // Catalog failures leave the VK cover in place.
        }
        finally { if (_panelRequest == request) _panelRequest = null; }
    }

    private static async Task<BitmapSource?> FindPanelCoverAsync(string artist, string title, double seconds,
        BitmapSource reference, CancellationToken token)
    {
        var url = await Lookup.SearchForCoverArtAsync(artist, title, seconds, token).ConfigureAwait(false);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || !uri.IsDefaultPort ||
            !uri.IdnHost.EndsWith(".mzstatic.com", StringComparison.OrdinalIgnoreCase)) return null;
        var result = await DownloadImageAsync(Catalog, uri, 600, token).ConfigureAwait(false);
        if (result is not { } cover || cover.Width < 480 || cover.Image.PixelHeight < 480) return null;

        // Compare spatial color samples to avoid switching to a compilation or alternate sleeve.
        var original = SampleCover(reference);
        var candidate = SampleCover(cover.Image);
        var difference = 0;
        for (int i = 0; i < original.Length; i++)
            difference += Math.Abs(original[i] - candidate[i]);
        return difference <= 22 * original.Length ? cover.Image : null;
    }

    private static byte[] SampleCover(BitmapSource source)
    {
        const int size = 12;
        var scaled = new TransformedBitmap(source,
            new System.Windows.Media.ScaleTransform((double)size / source.PixelWidth, (double)size / source.PixelHeight));
        var rgb = new FormatConvertedBitmap(scaled, System.Windows.Media.PixelFormats.Bgr24, null, 0);
        var pixels = new byte[size * size * 3];
        rgb.CopyPixels(new System.Windows.Int32Rect(0, 0, size, size), pixels, size * 3, 0);
        return pixels;
    }
}
