using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using Artwork.Core.Models;
using Artwork.Win.ViewModels;
using Artwork.Core.Services;
using Microsoft.Web.WebView2.Core;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private sealed record MediaSource(Uri Address, int Length, int Seconds);
    private readonly Dictionary<string, MediaSource> _sources = [];
    private MotherlandTrack? _requested;

    // VK also buffers adjacent tracks. Associate only clear AAC manifests matching
    // the requested duration.
    private async void ObserveAudio(object? sender, CoreWebView2WebResourceResponseReceivedEventArgs args)
    {
        var track = _requested;
        if (track == null || track.Seconds <= 0 || sender != Browser?.CoreWebView2) return;
        try
        {
            if (!Uri.TryCreate(args.Request.Uri, UriKind.Absolute, out var address) ||
                address.Scheme != "https" || !address.Query.Contains("bytes=")) return;
            var headers = args.Response.Headers;
            if (!headers.Contains("Content-Range") || !headers.Contains("Content-Type") ||
                !headers.GetHeader("Content-Type").StartsWith("audio/mp4") ||
                !ContentRangeHeaderValue.TryParse(headers.GetHeader("Content-Range"), out var range) ||
                range.From != 0 || range.To is not (> 0 and < 65536) || range.Length is not (> 0 and < 104857600)) return;
            using var content = await args.Response.GetContentAsync();
            if (content == null) return;
            var header = new byte[(int)range.To.Value + 1];
            await content.ReadExactlyAsync(header);
            var seconds = AudioExport.Duration(header);
            if (!IsLoaded || track != _requested || Math.Abs(seconds - track.Seconds) > 2 || seconds <= 0) return;
            if (_sources.Count >= 32) _sources.Remove(_sources.Keys.First());
            _sources[track.Key] = new MediaSource(address, (int)range.Length.Value, seconds);
        }
        catch (Exception) { /* VK may discard a buffered response when skipping. */ }
    }

    private async Task ApproveAsync(string key)
    {
        if (!SaveButton.IsEnabled || Window.GetWindow(this)?.DataContext is not MainWindowViewModel shell) return;
        var model = Model;
        SaveButton.IsEnabled = false;
        bool saved = false;
        try
        {
            if (key != ActiveApprovalKey)
            {
                if (model.PlaybackRow(key) is not { Available: true } target)
                {
                    model.Status = "Трек недоступен в подборке.";
                    return;
                }
                if (target.LocalPath != null)
                {
                    shell.ShowNotification("Трек уже в медиатеке.");
                    return;
                }

                var opening = PlayTrack(target.Id, true);
                var request = _playRevision;
                await opening;
                if (!IsLoaded || DataContext != model || request != _playRevision || key != ActiveApprovalKey) return;
                if (model.PlaybackRow(key)?.LocalPath != null)
                    shell.ShowNotification("Трек уже в медиатеке.");
                else
                    shell.ShowNotification("Версия найдена в VK. Файла в медиатеке нет.", warning: true);
                return;
            }

            if (Environment.GetCommandLineArgs().Contains("--preview") || model.Selected is not { } row) return;
            shell.ShowNotification("Сохраняем MP3…", busy: true);
            var revision = _playRevision;
            var unrated = model.Mode == 0;
            var result = await ExportAsync(row, true);
            if (result.SavedPath == null)
            {
                shell.ShowNotification(result.Message, error: true);
                return;
            }
            saved = true;
            shell.ShowNotification(result.Message, warning: !result.HasCover);
            if (unrated && IsLoaded && DataContext == model && revision == _playRevision)
                await model.AdvanceAfterApprovalAsync(key, result.SavedPath);
        }
        catch (Exception) when (saved) { shell.ShowNotification("MP3 сохранён. Не удалось перейти к следующему треку.", warning: true); }
        catch (Exception) { shell.ShowNotification("Не удалось сохранить MP3.", error: true); }
        finally { SaveButton.IsEnabled = true; }
    }

    private async Task<AudioExportResult> ExportAsync(PlayerRow? row, bool save)
    {
        var folder = Model.MusicFolder;
        if (!Directory.Exists(folder)) return new("Выбери доступную папку музыки в настройках.");
        var track = row?.Track;
        if (row == null || track == null || !_sources.TryGetValue(track.Key, out var media))
            return new("Полная запись пока недоступна.");
        try
        {
            var cover = await ExportCoverAsync(row);
            using var handler = new HttpClientHandler { UseProxy = _proxy != null, AllowAutoRedirect = false };
            if (_proxy != null) handler.Proxy = new WebProxy("http://127.0.0.1:" + _proxy.Port);
            using var client = new HttpClient(handler) { MaxResponseContentBufferSize = media.Length };
            client.DefaultRequestHeaders.Referrer = new Uri("https://vk.ru/");
            client.DefaultRequestHeaders.Add("Origin", "https://vk.ru");
            var source = media.Address.AbsoluteUri;
            var target = System.Text.RegularExpressions.Regex.Replace(source,
                @"([?&]bytes=)0(?:-|%2[Dd])\d+", "${1}0-" + (media.Length - 1));
            if (source == target) return new("VK не предоставил полный файл.");
            using var timeout = new CancellationTokenSource(client.Timeout);
            using var response = await client.GetAsync(target, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode) return new("VK не предоставил файл. Попробуй включить трек снова.");
            if (response.Content.Headers.ContentLength is long length && length != media.Length)
                return new("Размер записи не совпал. Файл не сохранён.");
            // The manifest already bounded the length. Read once into the final buffer.
            var data = new byte[media.Length];
            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            await stream.ReadExactlyAsync(data, timeout.Token);
            if (await stream.ReadAsync(new byte[1], timeout.Token) != 0 || AudioExport.Duration(data) != media.Seconds)
                return new("Получена неполная запись. Файл не сохранён.");
            return await Task.Run(() => AudioExport.PrepareAsync(data, track, save, folder, cover));
        }
        catch (InvalidDataException ex) { return new(ex.Message); }
        catch (Exception) { return new("Не удалось сохранить запись. Проверь подключение, FFmpeg и папку музыки."); }
    }
}
