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

    private static async Task<string?> FindAlbumAsync(CoreWebView2 core, CatalogSong song, Task? cancelled = null)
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
            var timeout = Task.Delay(TimeSpan.FromSeconds(6));
            var result = await Task.WhenAny(opened.Task, cancelled ?? timeout, timeout);
            return result == opened.Task ? await opened.Task : null;
        }
        finally { core.SourceChanged -= LocationChanged; }
    }

    private async Task<VkSelection> FindVersionAsync(CatalogSong song,
        Func<string, Task<VkCandidate[]>> load, Func<Task<string?>> openAlbum, Action<string?>? matchedAlbum = null)
    {
        var selection = VkCatalogMatch.Select(song.Track, await load(song.SearchUri));
        if (selection.Choice != null || song.AlbumSearchUri is not { } query) return selection;

        using var albumWork = Operation("Проверяем альбом в VK…");
        if (query != song.SearchUri) await load(query);
        if (await openAlbum() is not { } album) return selection;
        selection = VkCatalogMatch.Select(song.Track, await load(album));
        if (selection.Choice != null) matchedAlbum?.Invoke(song.Album);
        return selection;
    }

    // Navigating the player itself would discard the paused track and its position.
    private async Task<string> LookupApprovalAsync(PlayerRow row)
    {
        if (!Model.Songs.TryGetValue(row.Key, out var song) || Browser?.CoreWebView2 is not { } player)
            return "Поиск в VK недоступен.";
        using var work = Operation("Ищем версию в VK…");
        var environment = player.Environment;
        var handle = new System.Windows.Interop.WindowInteropHelper(System.Windows.Window.GetWindow(this)).Handle;
        var lookup = await environment.CreateCoreWebView2ControllerAsync(handle);
        try
        {
            lookup.IsVisible = false;
            var core = lookup.CoreWebView2;
            core.IsMuted = true;
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Media);
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Image);
            core.WebResourceRequested += (_, args) =>
                args.Response = environment.CreateWebResourceResponse(null, 204, "No Content", "");
            TaskCompletionSource? ready = null;
            string? expected = null;
            core.DOMContentLoaded += async (_, _) =>
            {
                var signal = ready;
                if (signal == null || core.Source != expected) return;
                try { await core.ExecuteScriptAsync(SearchAdapter); }
                catch (Exception ex) { signal.TrySetException(ex); }
            };
            core.WebMessageReceived += (_, message) =>
            {
                if (message.Source == expected && message.WebMessageAsJson == "\"vk-search-ready\"")
                    ready?.TrySetResult();
            };
            core.NavigationCompleted += (_, result) =>
            {
                if (ready != null && (!result.IsSuccess || !IsMusicPage(core.Source)))
                    ready.TrySetException(new InvalidOperationException());
            };

            async Task<VkCandidate[]> LoadAsync(string uri)
            {
                expected = uri;
                ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
                core.Navigate(uri);
                await ready.Task.WaitAsync(TimeSpan.FromSeconds(30));
                ready = null;
                var json = await core.ExecuteScriptAsync("window.artworkSearchRows?.()");
                return JsonSerializer.Deserialize<VkCandidate[]>(json) ?? [];
            }

            var selection = await FindVersionAsync(song, LoadAsync,
                () => FindAlbumAsync(core, song));
            if (selection.Choice == null)
                return selection.Matches > 1 ? "В VK несколько подходящих версий." : "Версия в VK не найдена.";
            return Model.PlaybackRow(row.Key)?.LocalPath != null
                ? "Трек уже в медиатеке."
                : "Версия найдена в VK. Файла в медиатеке нет.";
        }
        catch (TimeoutException) { return "VK не ответил на запрос поиска."; }
        catch (Exception) { return "Не удалось выполнить поиск в VK."; }
        finally { lookup.Close(); }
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
        async Task<VkCandidate[]> LoadAsync(string uri)
        {
            ready = _searchReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _searchUri = uri;
            core.Navigate(uri);
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(30));
            if (!Current()) throw new OperationCanceledException();
            var json = await core.ExecuteScriptAsync("window.artworkSearchRows?.()");
            if (!Current()) throw new OperationCanceledException();
            return _candidates = JsonSerializer.Deserialize<VkCandidate[]>(json) ?? [];
        }

        async Task<string?> OpenAlbumAsync()
        {
            ready = _searchReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
            var album = await FindAlbumAsync(core, song, ready.Task);
            if (!Current()) throw new OperationCanceledException();
            return album;
        }

        try
        {
            var selection = await FindVersionAsync(song, LoadAsync, OpenAlbumAsync, album => _matchedAlbum = album);
            if (!Current()) return;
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
