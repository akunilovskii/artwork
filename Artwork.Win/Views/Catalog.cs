using System.Text.Json;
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

    private async Task SearchAndPlayAsync(PlayerRow row, int revision)
    {
        if (!Model.Songs.TryGetValue(row.Key, out var song)) return;
        using var work = Operation("Ищем версию в VK…");
        var core = Browser.CoreWebView2;
        await WakeVkAsync(core);
        if (revision != _playRevision || Model.LocalSong != null) return;
        _requested = null;
        _lastStart = null;
        _startDetails = null;
        Model.Status = "";
        _candidates = [];
        _vkChoice = null;
        _seekWhenReady = _pendingResume?.VkKey == row.Key ? _pendingResume : null;
        _pendingResume = null;
        UpdatePosition(0, 0);
        var ready = _searchReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
        bool Current() => _searchReady == ready && revision == _playRevision && IsLoaded &&
            core == Browser?.CoreWebView2 && Model.LocalSong == null && Model.PlaybackKey == row.Key;
        try
        {
            _searchUri = song.SearchUri;
            core.Navigate(_searchUri);
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(30));
            if (!Current()) return;
            var json = await core.ExecuteScriptAsync("window.artworkSearchRows?.()");
            if (!Current()) return;
            var candidates = JsonSerializer.Deserialize<VkCandidate[]>(json) ?? [];
            _candidates = candidates;
            var selection = VkCatalogMatch.Select(row.Track, candidates);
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
