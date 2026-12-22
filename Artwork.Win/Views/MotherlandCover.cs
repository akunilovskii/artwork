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

    private async void OnSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MotherlandViewModel.Selected)) await RequestCoverAsync();
    }

    private void ResetCover()
    {
        _coverRequest?.Cancel();
        _coverRequest = null;
        _coverKey = null;
        _coverWidth = 0;
        CoverImage.SetResourceReference(System.Windows.Controls.Image.SourceProperty, "CompactDisc");
    }

    private async Task RequestCoverAsync()
    {
        if (DataContext is not MotherlandViewModel model) return;
        var row = model.Selected;
        if (row?.Key != _coverKey) ResetCover();
        if (row == null || Browser?.CoreWebView2 == null) return;
        _coverKey = row.Key;
        var request = JsonSerializer.Serialize(new { key = row.Key, title = row.Title, artist = row.Artist });
        try { await Browser.ExecuteScriptAsync($"window.artworkShowCover?.({request})"); }
        catch (InvalidOperationException) { }
    }

    private async Task DisplayCoverAsync(string? key, JsonElement covers)
    {
        if (key == null || key != _coverKey || covers.GetArrayLength() == 0) return;
        _coverRequest?.Cancel();
        using var request = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        _coverRequest = request;
        try
        {
            using var handler = new HttpClientHandler { UseProxy = _proxy != null, AllowAutoRedirect = false };
            if (_proxy != null) handler.Proxy = new WebProxy("http://127.0.0.1:" + _proxy.Port);
            using var client = new HttpClient(handler) { MaxResponseContentBufferSize = 5_000_000 };
            client.DefaultRequestHeaders.Referrer = new Uri("https://vk.ru/");
            foreach (var item in covers.EnumerateArray().Take(6))
            {
                if (item.ValueKind != JsonValueKind.String ||
                    !Uri.TryCreate(item.GetString(), UriKind.Absolute, out var uri) ||
                    uri.Scheme != "https" || !uri.IsDefaultPort ||
                    !new[] { ".vkuserphoto.ru", ".userapi.com", ".vk-cdn.net", ".vk.com", ".vk.ru", ".vkuseraudio.net", ".vkuseraudio.ru" }
                        .Any(suffix => uri.IdnHost.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))) continue;
                try
                {
                    var bytes = await client.GetByteArrayAsync(uri, request.Token);
                    using var stream = new MemoryStream(bytes);
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                    var sourceWidth = frame.PixelWidth;
                    if (sourceWidth < _coverWidth) continue;
                    stream.Position = 0;
                    bitmap.DecodePixelWidth = Math.Min(480, sourceWidth);
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    if (request.IsCancellationRequested || key != _coverKey) return;
                    CoverImage.Source = bitmap;
                    _coverWidth = sourceWidth;
                    return;
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex) when (ex is HttpRequestException or IOException or NotSupportedException or ArgumentException or FormatException or System.Runtime.InteropServices.COMException)
                {
                    // VK may offer alternate sizes or a different format for the same track.
                }
            }
        }
        finally { if (_coverRequest == request) _coverRequest = null; }
    }
}
