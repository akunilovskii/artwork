using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;
using Artwork.Core.Services;
using Artwork.Win.Services;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private CancellationTokenSource? _catalogLoad;

    private async Task LoadCatalogAsync(bool online)
    {
        _catalogLoad?.Cancel();
        using var request = _catalogLoad = new CancellationTokenSource();
        var token = request.Token;
        var model = Model;
        var folder = model.MusicFolder;
        var library = new CatalogLibrary(folder);
        using var work = Operation(online ? "Обновляем подборку…" : "Открываем подборку…");
        try
        {
            if (model.Songs.Count == 0)
                Apply(await library.ReadAsync(token));
            if (!online) return;
            if (_proxy == null)
            {
                model.Status = "Для обновления подборки подключи VPN.";
                return;
            }
            Apply(await library.RefreshAsync(_proxy.Port, token));
            model.Status = "";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception)
        {
            if (!token.IsCancellationRequested)
                model.Status = model.Songs.Count > 0 ? "Не удалось обновить подборку. Показана локальная копия." :
                    "Подборка недоступна. Проверь VPN и обнови список.";
        }
        finally { if (_catalogLoad == request) _catalogLoad = null; }

        void Apply(List<CatalogEntry> entries)
        {
            token.ThrowIfCancellationRequested();
            if (!IsLoaded || entries.Count == 0) return;
            var wasPopulated = model.Songs.Count > 0;
            model.ApplyCatalog(entries);
            if (folder != model.MusicFolder) _ = model.MatchFilesAsync(true);
            if (!wasPopulated) RestoreVkSelection();
            if (_firstRowsMs == null && model.Rows.Count > 0)
            {
                using var process = System.Diagnostics.Process.GetCurrentProcess();
                _firstRowsMs = (long)(DateTime.Now - process.StartTime).TotalMilliseconds;
            }
        }
    }

    private static readonly string SearchAdapter = ReadScript("VkCatalogSearch.js");
    private TaskCompletionSource? _searchReady;
    private string? _searchUri;
    private VkCandidate? _vkChoice;
    private VkCandidate[] _candidates = [];
    private TaskCompletionSource<string>? _playStart;
    private string? _lastStart;
    private JsonElement? _startDetails;

    private string? _matchedAlbum;

    private static async Task<string?> FindAlbumAsync(CoreWebView2 core, CatalogSong song, Task cancelled)
    {
        var opened = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        void LocationChanged(object? sender, CoreWebView2SourceChangedEventArgs args)
        {
            if (!core.Source.StartsWith(Url + "?", StringComparison.Ordinal)) return;
            var match = Regex.Match(Uri.UnescapeDataString(new Uri(core.Source).Query),
                @"[?&]z=audio_playlist(-?[0-9]+_[0-9]+)(?:_[a-zA-Z0-9]+)?(?:[&/]|$)");
            if (match.Success) opened.TrySetResult("https://vk.ru/music/playlist/" + match.Groups[1].Value);
        }

        core.SourceChanged += LocationChanged;
        try
        {
            var click = $"window.artworkOpenAlbum?.({JsonSerializer.Serialize(song.Track.Artist)}, {JsonSerializer.Serialize(song.Album)})";
            if (await core.ExecuteScriptAsync(click) != "true") return null;
            var result = await Task.WhenAny(opened.Task, cancelled, Task.Delay(TimeSpan.FromSeconds(6)));
            return result == opened.Task ? await opened.Task : null;
        }
        finally { core.SourceChanged -= LocationChanged; }
    }

    private async Task SearchAndPlayAsync(PlayerRow row, int revision)
    {
        if (!Model.Songs.TryGetValue(row.Key, out var song)) return;
        using var work = Operation("Ищем версию в VK…");
        var core = Browser.CoreWebView2;
        await WakeVkAsync(core);
        if (revision != _playRevision || Model.LocalSong != null) return;
        _requested = null;
        _lastStart = null;
        _matchedAlbum = null;
        _startDetails = null;
        Model.Status = "";
        _candidates = [];
        _vkChoice = null;
        _seekWhenReady = _pendingResume?.VkKey == row.Key ? _pendingResume : null;
        _pendingResume = null;
        UpdatePosition(0, 0);
        TaskCompletionSource? ready = null;
        bool Current() => _searchReady == ready && revision == _playRevision && IsLoaded &&
            core == Browser?.CoreWebView2 && Model.LocalSong == null && Model.PlaybackKey == row.Key;
        async Task NavigateAsync(string uri)
        {
            ready = _searchReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _searchUri = uri;
            core.Navigate(uri);
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(30));
            if (!Current()) throw new OperationCanceledException();
        }

        async Task<VkSelection> ReadSelectionAsync()
        {
            var json = await core.ExecuteScriptAsync("window.artworkSearchRows?.()");
            if (!Current()) throw new OperationCanceledException();
            _candidates = JsonSerializer.Deserialize<VkCandidate[]>(json) ?? [];
            return VkCatalogMatch.Select(row.Track, _candidates);
        }

        try
        {
            await NavigateAsync(song.SearchUri);
            var selection = await ReadSelectionAsync();
            if (selection.Choice == null && song.AlbumSearchUri is { } query)
            {
                using var albumWork = Operation("Проверяем альбом в VK…");
                if (query != song.SearchUri) await NavigateAsync(query);
                ready = _searchReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
                var album = await FindAlbumAsync(core, song, ready.Task);
                if (!Current()) return;
                if (album != null)
                {
                    await NavigateAsync(album);
                    selection = await ReadSelectionAsync();
                    if (selection.Choice != null) _matchedAlbum = song.Album;
                }
            }
            if (selection.Choice is not { } match)
            {
                Model.RecordSearchResult(row.Key, matched: false);
                Model.Status = selection.Matches > 1 ? "В VK несколько одинаково подходящих версий." :
                    "Версия в VK не найдена. Нажми на трек для повторного поиска.";
                return;
            }
            _vkChoice = match;
            Model.RecordSearchResult(row.Key, matched: true);
            if (Environment.GetCommandLineArgs().Contains("--preview"))
            {
                Model.Status = "Версия найдена в VK.";
                return;
            }
            _requested = row.Track;
            _playGraceUntil = Environment.TickCount64 + 30000;
            using var starting = Operation("Ждём начала воспроизведения в VK…");
            var start = _playStart = new(TaskCreationOptions.RunContinuationsAsynchronously);
            var clicked = await core.ExecuteScriptAsync(
                $"window.artworkSelectMatch?.({JsonSerializer.Serialize(match)}, {JsonSerializer.Serialize(row.Key)}, {revision})");
            if (!Current()) return;
            string outcome;
            try
            {
                outcome = clicked == "true" ? await start.Task.WaitAsync(TimeSpan.FromSeconds(15)) : "MissingButton";
            }
            catch (TimeoutException) { outcome = "Timeout"; }
            if (!Current()) return;
            _lastStart = outcome;
            if (outcome != "Playing")
            {
                var details = await core.ExecuteScriptAsync("window.artworkPlaybackState?.()");
                if (!Current()) return;
                _startDetails = JsonSerializer.Deserialize<JsonElement?>(details);
                if (start.Task.IsCompletedSuccessfully) outcome = _lastStart = start.Task.Result;
                if (outcome is not ("Playing" or "Timeout")) _requested = null;
            }
            Model.Status = outcome switch
            {
                "Playing" => "",
                "NotAllowedError" => "VK заблокировал запуск. Открой VK в настройках и проверь воспроизведение.",
                "NotSupportedError" => "VK не поддерживает воспроизведение этой записи.",
                "MissingButton" => "Результаты VK изменились. Выбери трек ещё раз.",
                "Timeout" => "VK не подтвердил запуск за 15 секунд. Нажми ещё раз для повтора.",
                _ => "VK не запустил трек. Проверь доступ к записи."
            };
            UpdateTaskbar();
        }
        catch (Exception) when (!Current()) { }
        catch (InvalidOperationException) { Model.Status = "Проверь подключение и вход в VK в настройках."; }
        finally
        {
            if (_searchReady == ready)
            {
                _playStart = null;
                _searchReady = null;
                _searchUri = null;
                ScheduleIdle(core);
            }
        }
    }
}
