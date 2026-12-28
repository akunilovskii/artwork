using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Artwork.Core.Models;
using Artwork.Core.Services;
using Artwork.Win.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Web.WebView2.Wpf;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private sealed class CatalogRow(CatalogSong song, bool rejected, bool saved, bool active) : ObservableObject
    {
        public CatalogSong Song => song;
        public string Title => song.Track.Title;
        public string Artist => song.Track.Artist;
        public string Date => song.Added.ToLocalTime().ToString("dd.MM.yy");
        public string Duration => SongItem.FormatDuration(song.Track.Seconds);
        public bool CanReject => !saved;
        public bool Rejected { get; set; } = rejected;
        public bool Active => active;
        public string Action => saved ? "Одобрено" : Rejected ? "Вернуть" : "Отклонить";
        private BitmapSource? _thumbnail;
        public BitmapSource? Thumbnail { get => _thumbnail; set => SetProperty(ref _thumbnail, value); }
    }

    private static readonly string CatalogPath = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "Artwork", "Motherland.sqlite");
    private List<CatalogRow> _catalogRows = [];
    private int _catalogPage;
    private bool _ascending;
    private CancellationTokenSource? _catalogLoad;
    private CancellationTokenSource? _coversLoad;
    private const string CatalogHint = "Треки из очереди VK открываются в плеере · Для остальных доступен поиск";
    private WebView2? _searchView;

    private async void OpenCatalog(object sender, RoutedEventArgs e)
    {
        await ShowCatalogAsync();
    }

    private Task ShowCatalogAsync()
    {
        CatalogFilter.SelectedIndex = Math.Clamp(Model.Preferences.CatalogFilter, 0, 4);
        CatalogPanel.Visibility = Visibility.Visible;
        return LoadCatalogAsync(true);
    }

    private async void RefreshCatalog(object sender, RoutedEventArgs e) => await LoadCatalogAsync(true);

    private void CloseCatalog(object sender, RoutedEventArgs e)
    {
        HideCatalog();
    }

    private void HideCatalog()
    {
        CatalogPanel.Visibility = Visibility.Collapsed;
        _catalogLoad?.Cancel();
        _coversLoad?.Cancel();
        DisposeSearch();
    }

    private async Task LoadCatalogAsync(bool online)
    {
        _catalogLoad?.Cancel();
        using var request = _catalogLoad = new CancellationTokenSource();
        var token = request.Token;
        var folder = Model.MusicFolder;
        var proxy = _proxy;
        using var notice = Operation("Открываем каталог…");
        try
        {
            async Task ReadAsync()
            {
                var rows = await Task.Run(() =>
                {
                    using var db = new MotherlandCatalog(CatalogPath);
                    var local = LocalMusicIndex.Scan(folder);
                    return db.Read().Select(x => new CatalogRow(x.Song, x.Rejected,
                        local.Find(x.Song.Track) != null, x.Active)).ToList();
                }, token);
                token.ThrowIfCancellationRequested();
                _catalogRows = rows;
                RenderCatalog();
            }

            await ReadAsync();
            if (!online) return;
            if (proxy == null)
            {
                CatalogSummary.Text = "Локальная копия · Для обновления подключи VPN в настройках.";
                return;
            }
            using var client = new HttpClient(new HttpClientHandler
            {
                Proxy = new WebProxy("http://127.0.0.1:" + proxy.Port), AllowAutoRedirect = false
            }) { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 16_000_000 };
            var json = await client.GetStringAsync(MotherlandCatalog.Endpoint, token);
            var legacy = Path.Combine(Path.GetDirectoryName(CatalogPath)!, "MotherlandBest.json");
            await Task.Run(() =>
            {
                var songs = MotherlandCatalog.Parse(json);
                var queue = MotherlandQueue.Load(legacy);
                token.ThrowIfCancellationRequested();
                using var db = new MotherlandCatalog(CatalogPath);
                db.Update(songs, queue);
            }, token);
            await ReadAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception)
        {
            if (!token.IsCancellationRequested)
                CatalogSummary.Text = _catalogRows.Count > 0 ? "Не удалось обновить · Показана локальная копия" : "Каталог недоступен. Проверь VPN и повтори обновление.";
        }
        finally { if (_catalogLoad == request) _catalogLoad = null; }
    }

    private void FilterCatalog(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || !CatalogPanel.IsVisible) return;
        DisposeSearch();
        Model.RememberCatalogFilter(CatalogFilter.SelectedIndex);
        RenderCatalog(true);
    }
    private void QueryCatalog(object sender, TextChangedEventArgs e)
    {
        if (!IsLoaded) return;
        DisposeSearch();
        RenderCatalog(true);
    }
    private void SortCatalog(object sender, RoutedEventArgs e)
    {
        DisposeSearch();
        _ascending = !_ascending;
        CatalogSort.Content = _ascending ? "Сначала старые" : "Сначала новые";
        RenderCatalog(true);
    }

    private int _catalogSize;
    private void ResizeCatalog(object sender, SizeChangedEventArgs e)
    {
        if (!IsLoaded || !CatalogPanel.IsVisible) return;
        int size = Model.Size;
        var list = (ListBox)sender;
        double height = Math.Max(32, Math.Floor((list.ActualHeight - 4) / (size == 24 ? 12 : size)) - 3);
        list.Resources["CatalogHeight"] = Math.Min(54, height);
        list.Resources["CatalogThumb"] = Math.Clamp(height - 5, 22, 42);
        if (size != _catalogSize)
        {
            _catalogPage = _catalogPage * _catalogSize / size;
            RenderCatalog();
        }
    }

    private void PageCatalog(object sender, RoutedEventArgs e)
    {
        DisposeSearch();
        _catalogPage += sender == CatalogNext ? 1 : -1;
        RenderCatalog();
    }

    private async void RenderCatalog(bool reset = false)
    {
        if (CatalogRows == null || !IsLoaded || CatalogPanel.Visibility != Visibility.Visible) return;
        var query = CatalogQuery.Text.Trim();
        var filtered = _catalogRows.Where(x => CatalogFilter.SelectedIndex switch
        {
            1 => x.Active && x.CanReject && !x.Rejected,
            2 => x.Active && !x.CanReject,
            3 => x.Active && x.CanReject && x.Rejected,
            4 => !x.Active,
            _ => x.Active
        }).Where(x => x.Song.Track.Label.Contains(query, StringComparison.CurrentCultureIgnoreCase));
        var rows = (_ascending ? filtered.Reverse() : filtered).ToArray();
        int size = _catalogSize = Model.Size;
        _catalogPage = reset ? 0 : Math.Clamp(_catalogPage, 0, Math.Max(0, (rows.Length - 1) / size));
        int start = _catalogPage * size;
        var page = rows.Skip(start).Take(size).ToArray();
        CatalogPrev.IsEnabled = start > 0;
        CatalogNext.IsEnabled = start + size < rows.Length;
        CatalogRange.Text = rows.Length == 0 ? "Нет треков" : $"{start + 1}–{start + page.Length} из {rows.Length}";
        if (_searchView == null) CatalogSummary.Text = CatalogHint;
        CatalogRows.ItemsSource = page;
        if (page.Length > 0) CatalogRows.ScrollIntoView(page[0]);
        _coversLoad?.Cancel();
        if (_proxy == null) return;
        using var covers = _coversLoad = new CancellationTokenSource();
        try
        {
            using var client = CreateArtClient();
            client.DefaultRequestHeaders.Referrer = null;
            await Task.WhenAll(page.Where(x => x.Thumbnail == null && x.Song.Cover != null).Select(async row =>
            {
                if (Uri.TryCreate(row.Song.Cover, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
                    uri.IdnHost == "avatars.yandex.net" && uri.IsDefaultPort)
                    row.Thumbnail = (await DownloadImageAsync(client, uri, 100, covers.Token))?.Image;
            }));
        }
        finally { if (_coversLoad == covers) _coversLoad = null; }
    }

    private void RejectCatalog(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CatalogRow { CanReject: true } row }) return;
        try
        {
            using var db = new MotherlandCatalog(CatalogPath);
            db.Reject(row.Song.Track.Key, !row.Rejected);
            row.Rejected = !row.Rejected;
            RenderCatalog();
        }
        catch (Exception) { Model.Status = "Не удалось записать оценку."; }
    }

    private void CloseCatalogSearch(object sender, RoutedEventArgs e) => DisposeSearch();

    private void DisposeSearch()
    {
        PlayerPanel.IsEnabled = true;
        CatalogRows.Visibility = Visibility.Visible;
        CatalogSearch.Visibility = Visibility.Hidden;
        ShowVkResult.Visibility = Visibility.Collapsed;
        VkSearchHost.Content = null;
        _searchView?.Dispose();
        _searchView = null;
        _candidateCount = 0;
        _vkChoice = null;
        CatalogSummary.Text = CatalogHint;
    }

    private static readonly string SearchAdapter = ReadScript("VkCatalogSearch.js");
    private int _candidateCount;
    private VkCandidate? _vkChoice;

    private async Task SelectVkResultAsync(WebView2 view, CatalogRow row)
    {
        try
        {
            var core = view.CoreWebView2;
            var data = await core.ExecuteScriptAsync("window.artworkSearchRows?.()");
            if (_searchView != view) return;
            var results = JsonSerializer.Deserialize<VkCandidate[]>(data) ?? [];
            _candidateCount = results.Length;
            var selection = VkCatalogMatch.Select(row.Song.Track, results);
            if (selection.Choice is not { } match)
            {
                CatalogSummary.Text = selection.Matches > 1 ? "Несколько версий одинаково близки по длительности. Выбери вручную."
                    : "Надёжного совпадения нет. Выбери трек в VK.";
                return;
            }
            _vkChoice = match;
            var delta = Math.Abs(match.Seconds - row.Song.Track.Seconds);
            var difference = delta == 0 ? "точно" : $"разница {delta} с";
            CatalogSummary.Text = $"VK · {SongItem.FormatDuration(match.Seconds)} ({difference}) · {match.Title} / {match.Artist}";
        }
        catch (Exception)
        {
            if (_searchView == view) CatalogSummary.Text = "Не удалось сравнить версии. Выбери трек в VK.";
        }
    }

    private async void ShowCatalogResult(object sender, RoutedEventArgs e)
    {
        var view = _searchView;
        if (view?.CoreWebView2 == null) return;
        try
        {
            if (_localPlayer != null) SetLocalPlaying(false);
            else if (Browser?.CoreWebView2 is { IsSuspended: false }) await RunVkAsync(PauseScript);
            if (_searchView != view) return;
            CatalogRows.Visibility = Visibility.Collapsed;
            PlayerPanel.IsEnabled = false;
            CatalogSearch.Visibility = Visibility.Visible;
            ShowVkResult.Visibility = Visibility.Collapsed;
            view.CoreWebView2.IsMuted = Environment.GetCommandLineArgs().Contains("--preview");
            if (_vkChoice != null)
            {
                var selected = await view.CoreWebView2.ExecuteScriptAsync($"window.artworkSelectMatch?.({JsonSerializer.Serialize(_vkChoice)})");
                if (_searchView == view && selected != "true")
                {
                    _vkChoice = null;
                    CatalogSummary.Text = "Результаты VK обновились. Выбери трек вручную.";
                }
            }
        }
        catch (Exception)
        {
            if (_searchView == view) Model.Status = "Не удалось открыть результат VK.";
        }
    }

    private async void SearchCatalogVk(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CatalogRow row }) return;
        using var work = Operation("Ищем в VK…");
        DisposeSearch();
        var revision = _playRevision;
        var view = _searchView = new WebView2();
        VkSearchHost.Content = view;
        CatalogSummary.Text = $"Поиск VK · {row.Duration} · {row.Title} / {row.Artist}";
        VkSearchTitle.Text = $"{row.Artist} / {row.Title} · {row.Duration}";
        try
        {
            await RestoreBrowserAsync();
            if (_searchView != view) return;
            var vk = Browser?.CoreWebView2 ?? throw new InvalidOperationException();
            await view.EnsureCoreWebView2Async(vk.Environment);
            if (_searchView != view) return;
            view.CoreWebView2.IsMuted = true;
            var core = view.CoreWebView2;
            bool awaitingRows = true;
            core.WebMessageReceived += async (_, message) =>
            {
                if (!awaitingRows || _searchView != view || message.WebMessageAsJson != "\"vk-search-ready\"" ||
                    !Uri.TryCreate(message.Source, UriKind.Absolute, out var uri) || uri.GetLeftPart(UriPartial.Authority) != "https://vk.ru") return;
                awaitingRows = false;
                await SelectVkResultAsync(view, row);
                if (_searchView != view) return;
                // Reuse the playlist action only for the same VK recording and a still-current click.
                if (_vkChoice is { Id.Length: > 0 } chosen && revision == _playRevision &&
                    CatalogPanel.IsVisible && Model.PlaybackRow(chosen.Id) is { Available: true } track &&
                    VkCatalogMatch.SameRecording(track.Track, chosen))
                {
                    HideCatalog();
                    await ListenToRowAsync(track);
                    return;
                }
                ShowVkResult.Visibility = Visibility.Visible;
            };
            core.DOMContentLoaded += async (_, _) =>
            {
                if (!awaitingRows || _searchView != view || !core.Source.StartsWith("https://vk.ru/", StringComparison.Ordinal)) return;
                try { await core.ExecuteScriptAsync(SearchAdapter); }
                catch (Exception)
                {
                    if (_searchView != view) return;
                    ShowVkResult.Visibility = Visibility.Visible;
                    CatalogSummary.Text = "Не удалось сравнить версии. Выбери трек в VK.";
                }
            };
            core.NavigationCompleted += (_, navigation) =>
            {
                if (!awaitingRows || _searchView != view || (navigation.IsSuccess && core.Source.StartsWith("https://vk.ru/", StringComparison.Ordinal))) return;
                ShowVkResult.Visibility = Visibility.Visible;
                CatalogSummary.Text = "Проверь подключение и вход в VK.";
            };
            view.CoreWebView2.NewWindowRequested += (_, args) => args.Handled = true;
            view.CoreWebView2.Navigate(row.Song.SearchUri);
        }
        catch (Exception)
        {
            if (_searchView != view) return;
            DisposeSearch();
            Model.Status = "Поиск VK недоступен. Проверь вход и подключение.";
        }
    }
}
