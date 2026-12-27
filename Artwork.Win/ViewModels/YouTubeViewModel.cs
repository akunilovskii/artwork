using System.Collections.ObjectModel;
using System.IO;
using Artwork.Core.Configuration;
using Artwork.Core.Models;
using Artwork.Core.Services;
using Artwork.Win.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Artwork.Win.ViewModels;

public enum PlaylistView { Library, Missing, Review, Playlist }

public partial class YouTubeViewModel : ObservableObject
{
    private readonly IYouTubeWorkflowService _workflow;
    private readonly ISettingsStore _settingsStore;
    private readonly IDialogService _dialogs;
    private readonly ScanViewModel _library;
    private readonly Dictionary<string, YouTubeCandidateItem> _matches = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, double> _videoSeconds = new(StringComparer.Ordinal);
    private PlaylistIndex? _index;
    private SongItem[] _rows = [];
    private int _folderRevision;
    private int _accountRevision;
    private Task<IReadOnlyList<PlaylistOption>>? _initialPlaylists;
    [ObservableProperty] private bool? accountAvailable;
    [ObservableProperty] private bool? folderReady;
    public SongCollection Songs { get; } = new("Выбери плейлист или войди в YouTube через настройки.");
    public SongCollection DisplaySongs { get; } = new("Загружаем медиатеку…");
    public SongCollection Library => _library.Songs;
    public ObservableCollection<PlaylistOption> Playlists { get; } = [];
    [ObservableProperty] private string musicFolder = "";
    [ObservableProperty] private bool folderAvailable;
    [ObservableProperty] private string folderStatus = "Проверяем…";
    [ObservableProperty] private PlaylistOption? selectedPlaylist;
    [ObservableProperty] private PlaylistView scope;
    [ObservableProperty] private string? playlistNotice;
    [ObservableProperty] private int progressValue;
    [ObservableProperty] private string progressMessage = "";
    [ObservableProperty] private bool isProgressIndeterminate;
    [ObservableProperty] private bool isBusy;
    public int MissingCount => _rows.Count(song => song.InPlaylist == false);
    public int ReviewCount => _rows.Count(song => song.Review);
    public int SelectedCount => Selected.Count();
    private SongItem[] _selectable = [];
    private bool _changingSelection;
    public bool HasSelectable => _selectable.Length > 0;
    public bool ShowExact => _selectable.Any(row => row.Review) && _selectable.Any(row => !row.Review);
    public bool? VisibleSelection
    {
        get
        {
            int count = _selectable.Count(row => row.Candidate!.IsSelected);
            if (count == 0) return false;
            return count == _selectable.Length ? true : null;
        }
        set
        {
            if (value.HasValue) SetSelection(value.Value || VisibleSelection == null, false);
        }
    }
    public int FoundCount => _rows.Count(song => song.Candidate?.CanSelect == true);
    private IEnumerable<YouTubeCandidateItem> Selected => _rows.Select(row => row.Candidate)
        .OfType<YouTubeCandidateItem>().Where(c => c.CanSelect && c.IsSelected);
    public bool CanChoosePlaylist => !IsBusy;
    public bool CanEdit => !IsBusy && FolderAvailable && Songs.IsLoaded && SelectedPlaylist != null;
    public bool CanFind => CanEdit && _rows.Any(row => row.InPlaylist == false && row.Candidate?.CanSelect != true);
    public string FindHint
    {
        get
        {
            if (IsBusy) return "Дождись завершения текущей операции.";
            if (!FolderAvailable) return "Проверь папку музыки в настройках.";
            if (SelectedPlaylist == null) return "Выбери плейлист YouTube Music.";
            if (!Songs.IsLoaded) return "Обнови плейлист, чтобы сравнить треки.";
            if (Library.IsLoading || Songs.IsLoading) return "Загружаем треки…";
            if (_rows.Length == 0) return "В медиатеке нет треков для поиска.";
            if (CanFind) return "Найти на YouTube треки, которых ещё нет в плейлисте.";
            return MissingCount == 0
                ? "Все треки медиатеки уже есть в этом плейлисте."
                : "Для всех недостающих треков уже найдены варианты.";
        }
    }

    public bool CanAdd => CanEdit && SelectedCount > 0;
    public bool CanSort => CanEdit && _rows.Count(row => row.InPlaylist == true) > 1;
    public bool AllExact => _selectable.All(row => row.Review || row.Candidate!.IsSelected);

    public YouTubeViewModel(IYouTubeWorkflowService workflow, ISettingsStore settingsStore,
        IDialogService dialogs, ScanViewModel library)
    {
        _workflow = workflow;
        _settingsStore = settingsStore;
        _dialogs = dialogs;
        _library = library;
        Library.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(SongCollection.Items) or nameof(SongCollection.Message))
                UpdateComparison();
        };
        Library.PropertyChanged += RefreshFindHint;
        Songs.PropertyChanged += RefreshFindHint;
        DisplaySongs.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(SongCollection.Visible)) return;
            _selectable = DisplaySongs.Visible.Where(row => row.Candidate?.CanSelect == true).ToArray();
            OnPropertyChanged(nameof(HasSelectable));
            OnPropertyChanged(nameof(ShowExact));
            OnPropertyChanged(nameof(VisibleSelection));
            OnPropertyChanged(nameof(AllExact));
        };
        settingsStore.SettingsChanged += (_, _) =>
        {
            if (MusicFolder != settingsStore.Current.MusicFolder) _ = CheckFolderAsync();
            if (!IsBusy) _ = CheckAccountAsync();
        };
        _ = CheckFolderAsync();
        _ = CheckAfterFirstLayoutAsync();
    }

    private void RefreshFindHint(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SongCollection.IsLoading)) OnPropertyChanged(nameof(FindHint));
    }

    private async Task CheckAfterFirstLayoutAsync()
    {
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        if (_accountRevision == 0 && !IsBusy && Playlists.Count == 0) await CheckAccountAsync();
    }

    private async Task CheckAccountAsync()
    {
        var revision = ++_accountRevision;
        var settings = _settingsStore.Current;
        if (!settings.HasYouTubeCredentials)
        {
            AccountAvailable = false;
            return;
        }
        AccountAvailable = null;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            _initialPlaylists = _workflow.GetPlaylistsAsync(settings, timeout.Token);
            await _initialPlaylists;
            if (revision == _accountRevision) AccountAvailable = true;
        }
        catch (Exception)
        {
            if (revision == _accountRevision)
            {
                AccountAvailable = false;
                _initialPlaylists = null;
            }
        }
    }

    internal void ClearCandidates()
    {
        _matches.Clear();
        UpdateComparison();
    }

    private void Register(YouTubeCandidateItem candidate)
    {
        _matches[candidate.File] = candidate;
        candidate.PropertyChanged += (_, e) =>
        {
            if (!_changingSelection && e.PropertyName == nameof(YouTubeCandidateItem.IsSelected)) UpdateActions();
        };
    }

    internal bool Suggest(int number, YouTubeSuggestion suggestion)
    {
        if (!CanEdit || Library.Items.FirstOrDefault(row => row.Number == number) is not { LocalPath: { } path } song ||
            song.Title != suggestion.Title || song.Artist != suggestion.Artist ||
            Math.Abs(song.Seconds - suggestion.Seconds) > 2 || !(song with { VideoId = suggestion.Id }).CanPreview ||
            string.IsNullOrWhiteSpace(suggestion.Channel) || string.IsNullOrWhiteSpace(suggestion.VideoTitle)) return false;
        _settingsStore.Current.YouTubeSuggestions[path] = suggestion;
        _settingsStore.SaveState();
        _matches.Remove(Path.GetFileName(path));
        UpdateComparison();
        return true;
    }

    [RelayCommand]
    private void ConfirmMatch(SongItem song)
    {
        if (!CanEdit || song.LocalPath is not { } path || !song.CanPreview || !song.Review ||
            !_rows.Contains(song)) return;
        var matches = _settingsStore.Current.VerifiedMatches;
        matches.TryGetValue(path, out var previous);
        matches[path] = new(song.Artist, song.Title, song.VideoId!, song.Seconds);
        try { _settingsStore.SaveState(); }
        catch (Exception)
        {
            if (previous == null) matches.Remove(path);
            else matches[path] = previous;
            _dialogs.Notify("Не удалось сохранить результат проверки");
            return;
        }
        UpdateComparison();
    }

    [ObservableProperty] private SongItem? versionTarget;
    [ObservableProperty] private string versionQuery = "";
    [ObservableProperty] private string versionMessage = "";
    [ObservableProperty] private SongItem[] versions = [];
    private CancellationTokenSource? _versionSearch;

    [RelayCommand]
    private void CloseVersions()
    {
        _versionSearch?.Cancel();
        VersionTarget = null;
        Versions = [];
    }

    [RelayCommand]
    private async Task OtherVersionsAsync(SongItem song)
    {
        if (!CanEdit || song.LocalPath == null || !_rows.Contains(song)) return;
        VersionTarget = song;
        VersionQuery = $"{song.Artist} {song.Title}";
        await SearchVersionsAsync();
    }

    [RelayCommand]
    private async Task SearchVersionsAsync()
    {
        if (!CanEdit || VersionTarget is not { } target || string.IsNullOrWhiteSpace(VersionQuery)) return;
        Versions = [];
        VersionMessage = "Ищем другие версии…";
        using var search = new CancellationTokenSource();
        _versionSearch = search;
        await RunAsync(VersionMessage, async () =>
        {
            try
            {
                var results = await _workflow.SearchVersionsAsync(_settingsStore.Current, VersionQuery.Trim(), target.VideoId, search.Token);
                if (search.IsCancellationRequested) return;
                foreach (var video in results) _videoSeconds[video.Id] = video.Duration.TotalSeconds;
                Versions = results.Where(v => _index?.ByVideo(v.Id) == null)
                    .OrderByDescending(v => YouTubeService.ContainsEquivalentPhrase(v.Title, target.Title))
                    .ThenBy(v => target.Seconds > 0 ? Math.Abs(v.Duration.TotalSeconds - target.Seconds) : 0)
                    .Select((v, i) => SongItem.FromVideo(i + 1, v.Id, v.Title, v.Channel) with
                    {
                        Seconds = v.Duration.TotalSeconds
                    }).Where(song => song.CanPreview).ToArray();
                VersionMessage = Versions.Length == 0 ? "Других версий вне плейлиста нет среди результатов. Измени запрос." : "";
            }
            catch (OperationCanceledException) when (search.IsCancellationRequested) { }
            catch (Exception) { VersionMessage = "Поиск не удался. Проверь подключение к YouTube и повтори."; }
            finally { _versionSearch = null; }
        });
    }

    [RelayCommand]
    private async Task ChooseVersionAsync(SongItem option)
    {
        if (!CanEdit || VersionTarget is not { LocalPath: { } path } target || !_rows.Contains(target) ||
            !Versions.Contains(option) || !option.CanPreview) return;
        var original = _index?.ByVideo(target.VideoId);
        if (target.InPlaylist == true && original == null) return;
        if (original != null && (_rows.Count(row => row.VideoId == target.VideoId) > 1 ||
            Songs.Items.Count(row => row.VideoId == target.VideoId) > 1))
        {
            _dialogs.Notify("Эта запись встречается несколько раз. Проверь дубликаты перед заменой.");
            return;
        }
        if (original != null && !_dialogs.ShowMessage("Заменить версию в YouTube Music?",
            $"В плейлисте «{PlaylistName}» заменить «{original.Title}» ({original.Channel}) на «{option.Title}» ({option.Artist})? Локальный MP3 останется без изменений.", true)) return;
        var settings = _settingsStore.Current;
        await RunAsync("Сохраняем выбранную версию…", async () =>
        {
            try
            {
                if (original != null) await _workflow.ReplaceVersionAsync(settings, original, option.VideoId!, CancellationToken.None);
                settings.YouTubeSuggestions[path] = new(target.Artist, target.Title, option.VideoId!, option.Artist, option.Title, target.Seconds);
                settings.VerifiedMatches[path] = new(target.Artist, target.Title, option.VideoId!, target.Seconds);
                _matches.Remove(Path.GetFileName(path));
                _settingsStore.SaveState();
                CloseVersions();
                _dialogs.Notify(original != null ? "Версия заменена в плейлисте" : "Версия выбрана. Отметь её для добавления в плейлист.");
            }
            finally
            {
                if (original != null) await LoadSongsAsync();
                else UpdateComparison();
            }
        });
    }

    private SongItem Compare(SongItem song)
    {
        _matches.TryGetValue(Path.GetFileName(song.LocalPath!), out var match);
        if (match?.LocalArtist != song.Artist || match.LocalTitle != song.Title) match = null;
        if (match == null && _settingsStore.Current.YouTubeSuggestions.TryGetValue(song.LocalPath!, out var saved) &&
            saved.Artist == song.Artist && saved.Title == song.Title && Math.Abs(saved.Seconds - song.Seconds) <= 2)
        {
            match = new YouTubeCandidateItem
            {
                File = Path.GetFileName(song.LocalPath!), LocalArtist = song.Artist, LocalTitle = song.Title,
                RemoteArtist = saved.Channel, RemoteTitle = saved.VideoTitle, RemoteUri = saved.Id, NeedsReview = true
            };
            Register(match);
        }
        var ready = Songs.IsLoaded && _index != null;
        var review = false;
        var approved = _settingsStore.Current.VerifiedMatches.GetValueOrDefault(song.LocalPath!);
        var manual = approved?.Artist == song.Artist && approved.Title == song.Title && approved.Seconds == song.Seconds;
        var entry = ready ? (manual ? _index!.ByVideo(approved!.VideoId) : null) ??
            _index!.Find(song.Artist, song.Title, match?.RemoteUri, out review) : null;
        var candidate = ready && entry == null ? match : null;
        var videoId = entry?.VideoId ?? candidate?.RemoteUri;
        var uncertain = entry != null ? review : candidate?.NeedsReview == true;
        var verified = uncertain && videoId != null &&
            _settingsStore.Current.VerifiedMatches.GetValueOrDefault(song.LocalPath!) ==
            new VerifiedMatch(song.Artist, song.Title, videoId, song.Seconds);
        var status = !ready ? (Songs.IsLoading || IsBusy ? "Проверяем…" : "Не проверено")
            : entry != null ? "В плейлисте"
            : candidate == null ? "Нет в плейлисте"
            : !candidate.CanSelect ? candidate.Status
            : "Найдено";
        return song with
        {
            PlaylistStatus = status, InPlaylist = ready ? entry != null : null,
            RemoteTitle = entry?.Title ?? candidate?.RemoteTitle,
            RemoteArtist = entry?.Channel ?? candidate?.RemoteArtist,
            RemoteSeconds = videoId == null ? 0 : _videoSeconds.GetValueOrDefault(videoId),
            VideoId = videoId,
            Review = uncertain && !verified,
            Candidate = candidate
        };
    }

    private void UpdateComparison()
    {
        PlaylistNotice = Songs.IsLoaded ? null : Songs.IsLoading || IsBusy ? "Проверяем плейлист…" : Songs.Message;
        _rows = Library.Items.Select(Compare).ToArray();
        if (VersionTarget != null && !_rows.Contains(VersionTarget)) CloseVersions();
        OnPropertyChanged(nameof(MissingCount));
        OnPropertyChanged(nameof(ReviewCount));
        OnPropertyChanged(nameof(FoundCount));
        UpdateActions();
        FilterRows();
    }

    private void UpdateActions()
    {
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(VisibleSelection));
        OnPropertyChanged(nameof(AllExact));
        OnPropertyChanged(nameof(CanChoosePlaylist));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanFind));
        OnPropertyChanged(nameof(FindHint));
        OnPropertyChanged(nameof(CanAdd));
        OnPropertyChanged(nameof(CanSort));
    }

    [RelayCommand]
    private void ChangeScope(PlaylistView value) => Scope = value;
    partial void OnScopeChanged(PlaylistView value) => FilterRows();
    partial void OnIsBusyChanged(bool value) => UpdateActions();
    partial void OnFolderAvailableChanged(bool value) => UpdateActions();

    private void FilterRows()
    {
        var playing = DisplaySongs.Current;
        DisplaySongs.Items = Scope switch
        {
            PlaylistView.Playlist => Songs.Items,
            PlaylistView.Missing => _rows.Where(song => song.InPlaylist == false).ToArray(),
            PlaylistView.Review => _rows.Where(song => song.Review).ToArray(),
            _ => _rows
        };
        if (playing != null)
            DisplaySongs.Current = _rows.FirstOrDefault(song => song.LocalPath == playing.LocalPath);
        DisplaySongs.Message = Scope switch
        {
            PlaylistView.Playlist => Songs.LoadedEmpty ? "Плейлист пока пуст" : Songs.Message,
            _ when _rows.Length == 0 => Library.Message,
            PlaylistView.Missing => PlaylistNotice ?? "Все треки медиатеки есть в плейлисте",
            PlaylistView.Review => PlaylistNotice ?? "Нет совпадений для проверки",
            _ => Library.Message
        };
    }

    [RelayCommand]
    private void SelectExact() => SetSelection(!AllExact, true);

    private void SetSelection(bool selected, bool exactOnly)
    {
        if (!CanEdit) return;
        _changingSelection = true;
        try
        {
            foreach (var row in _selectable)
                if (!exactOnly || !row.Review) row.Candidate!.IsSelected = selected;
        }
        finally
        {
            _changingSelection = false;
            UpdateActions();
        }
    }

    [RelayCommand]
    private async Task DiscoverAsync()
    {
        if (!CanFind) return;
        var pending = Library.Items.Where((song, i) => _rows[i] is { InPlaylist: false } row &&
                row.Candidate?.CanSelect != true)
            .Select(song => (Path.GetFileName(song.LocalPath!), song.Artist, song.Title, song.Seconds)).ToArray();
        var folder = MusicFolder;
        var playlist = SelectedPlaylist;
        if (Scope == PlaylistView.Playlist) Scope = PlaylistView.Missing;
        await RunAsync("Ищем треки…", async () =>
        {
            var results = await _workflow.DiscoverAsync(_settingsStore.Current, pending, CreateProgress());
            if (folder != MusicFolder || playlist != SelectedPlaylist) return;
            var files = Library.Items.ToDictionary(item => Path.GetFileName(item.LocalPath!), StringComparer.OrdinalIgnoreCase);
            foreach (var candidate in results)
            {
                if (candidate.RemoteSeconds > 0) _videoSeconds[candidate.RemoteUri] = candidate.RemoteSeconds;
                Register(candidate);
                if (candidate.CanSelect && files.TryGetValue(candidate.File, out var song) && song.LocalPath is { } path)
                    _settingsStore.Current.YouTubeSuggestions[path] = new(candidate.LocalArtist, candidate.LocalTitle,
                        candidate.RemoteUri, candidate.RemoteArtist, candidate.RemoteTitle, song.Seconds);
            }
            _settingsStore.SaveState();
            UpdateComparison();
            _dialogs.Notify($"Найдено {results.Count(c => c.CanSelect)} из {results.Count}");
        });
    }

    private async Task RunAsync(string message, Func<Task> action)
    {
        if (IsBusy) return;
        ProgressMessage = message;
        IsProgressIndeterminate = true;
        IsBusy = true;
        try { await action(); }
        catch (Exception ex) { _dialogs.ShowMessage("YouTube Music", ex.Message); }
        finally { IsBusy = false; }
    }

    private string[] LibraryOrder() => _rows
        .Where(row => row.InPlaylist == true || row.Candidate?.IsSelected == true)
        .Select(row => row.VideoId).OfType<string>().Where(id => id.Length > 0).Distinct().ToArray();

    [RelayCommand]
    private async Task SortAsync()
    {
        if (!CanSort || !_dialogs.ShowMessage("Порядок медиатеки",
            $"Расставить треки в «{SelectedPlaylist!.Name}» по порядку файлов? Состав плейлиста сохранится.", true)) return;
        await RunAsync("Упорядочиваем…", () => ApplyOrderAsync(LibraryOrder()));
    }

    private async Task ApplyOrderAsync(string[] order)
    {
        try
        {
            await _workflow.SortAsync(_settingsStore.Current, order);
            _dialogs.Notify("Порядок медиатеки применён");
        }
        catch
        {
            _dialogs.ShowMessage("Порядок треков", "Не удалось завершить сортировку. Проверь, что в YouTube выбран ручной порядок, и повтори.");
        }
        finally { await LoadSongsAsync(); }
    }

    [RelayCommand]
    private async Task AddSelectedAsync()
    {
        if (!CanAdd) return;
        var selected = Selected.ToArray();
        var order = LibraryOrder();
        await RunAsync("Добавляем треки…", async () =>
        {
            var results = await _workflow.AddSelectedAsync(_settingsStore.Current, selected, CreateProgress());
            var failed = results.Count(item => item.Outcome == YouTubePlaylistAddOutcome.Failed);
            if (failed < results.Count) await ApplyOrderAsync(order);
            if (failed > 0) _dialogs.ShowMessage("YouTube Music", $"Не удалось добавить {failed} из {results.Count}. Повтори попытку.");
        });
    }

    public async Task CheckFolderAsync()
    {
        var folder = _settingsStore.Current.MusicFolder;
        if (MusicFolder != folder)
        {
            FolderReady = null;
            MusicFolder = folder;
            ClearCandidates();
            FolderAvailable = false;
        }
        var revision = ++_folderRevision;
        bool available = await Task.Run(() =>
        {
            try
            {
                using var entries = Directory.EnumerateFiles(folder, "*", SearchOption.TopDirectoryOnly).GetEnumerator();
                entries.MoveNext();
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
        });
        if (_folderRevision != revision) return;
        FolderReady = FolderAvailable = available;
        FolderStatus = string.IsNullOrWhiteSpace(folder) ? "Не выбрана" : available ? "Доступна" : "Недоступна";
    }

    public async Task EnsurePlaylistsLoadedAsync()
    {
        _library.Initialize();
        _ = CheckFolderAsync();
        if ((Playlists.Count == 0 || !_settingsStore.Current.HasYouTubeCredentials) && !IsBusy)
        {
            await LoadPlaylistsAsync();
        }
    }

    [RelayCommand]
    private Task RefreshPlaylistsAsync()
    {
        if (IsBusy) return Task.CompletedTask;
        _library.Initialize();
        return Task.WhenAll(LoadPlaylistsAsync(), CheckFolderAsync());
    }

    partial void OnSelectedPlaylistChanged(PlaylistOption? value)
    {
        SavePlaylist();
        _ = LoadSongsAsync();
    }

    internal string PlaylistId => _settingsStore.Current.YouTubePlaylistId;
    internal string PlaylistName => _settingsStore.Current.YouTubePlaylistName;
    internal Task<IReadOnlyList<YouTubePlaylistEntry>> ReadPlaylistAsync(CancellationToken token) =>
        _workflow.GetTracksAsync(_settingsStore.Current, token);

    internal Task RemoveEntryAsync(YouTubePlaylistEntry entry, CancellationToken token) =>
        _workflow.RemoveEntryAsync(_settingsStore.Current, entry, token);

    private async Task LoadDurationsAsync(IReadOnlyList<YouTubePlaylistEntry> tracks, CancellationToken token)
    {
        var settings = _settingsStore.Current;
        var suggestions = Library.Items.Select(song => settings.YouTubeSuggestions.GetValueOrDefault(song.LocalPath!)?.Id);
        var ids = tracks.Select(track => track.VideoId).Concat(suggestions.OfType<string>())
            .Where(id => !_videoSeconds.ContainsKey(id)).ToArray();
        if (ids.Length == 0) return;
        // Optional metadata must never prevent playlist comparison.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            var durations = await _workflow.GetDurationsAsync(settings, ids, timeout.Token);
            foreach (var (id, time) in durations) _videoSeconds[id] = time.TotalSeconds;
        }
        catch (Exception ex) when (!token.IsCancellationRequested && ex is OperationCanceledException or
            System.Net.Http.HttpRequestException or InvalidOperationException or System.Text.Json.JsonException or FormatException) { }
    }

    internal async Task LoadSongsAsync()
    {
        CloseVersions();
        _index = null;
        var loading = Songs.LoadAsync(SelectedPlaylist == null ? null : async token =>
        {
            var tracks = await _workflow.GetTracksAsync(_settingsStore.Current, token);
            await LoadDurationsAsync(tracks, token);
            token.ThrowIfCancellationRequested();
            _index = new PlaylistIndex(tracks);
            return tracks.Select((track, i) => SongItem.FromVideo(i + 1, track.VideoId, track.Title, track.Channel) with
            {
                Seconds = _videoSeconds.GetValueOrDefault(track.VideoId)
            }).ToArray();
        });
        UpdateComparison();
        await loading;
        if (SelectedPlaylist != null && !Songs.IsLoading) AccountAvailable = Songs.IsLoaded;
        UpdateComparison();
    }

    private async Task LoadPlaylistsAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            if (!_settingsStore.Current.HasYouTubeCredentials)
            {
                SelectedPlaylist = null;
                Playlists.Clear();
                Songs.Message = "Войди в YouTube в настройках, чтобы загрузить плейлисты.";
                return;
            }
            _accountRevision++;
            ProgressMessage = "Загружаем плейлисты…";
            await Songs.LoadAsync(null);
            Songs.Message = ProgressMessage;
            UpdateComparison();
            IsProgressIndeterminate = true;
            var initial = Playlists.Count == 0 ? _initialPlaylists : null;
            _initialPlaylists = null;
            var playlists = await (initial ?? _workflow.GetPlaylistsAsync(_settingsStore.Current));
            AccountAvailable = true;
            SelectedPlaylist = null;
            Playlists.Clear();
            foreach (var playlist in playlists)
            {
                Playlists.Add(playlist);
            }

            SelectedPlaylist = Playlists.FirstOrDefault(item => item.Id == _settingsStore.Current.YouTubePlaylistId)
                ?? Playlists.FirstOrDefault();
            if (Playlists.Count == 0) Songs.Message = "Нет доступных плейлистов.";
            ProgressMessage = "";
        }
        catch (Exception exception)
        {
            AccountAvailable = false;
            ProgressMessage = exception.Message;
            Songs.Message = "Не удалось загрузить плейлисты. Проверь вход в YouTube.";
        }
        finally
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
            UpdateComparison();
        }
    }

    private Progress<YouTubeProgress> CreateProgress() => new(value =>
    {
        ProgressValue = value.Percentage;
        ProgressMessage = value.Message;
        IsProgressIndeterminate = value.IsIndeterminate;
    });

    private void SavePlaylist()
    {
        if (SelectedPlaylist is null)
        {
            return;
        }

        if (PlaylistId == SelectedPlaylist.Id && PlaylistName == SelectedPlaylist.Name) return;
        _settingsStore.Current.YouTubePlaylistId = SelectedPlaylist.Id;
        _settingsStore.Current.YouTubePlaylistName = SelectedPlaylist.Name;
        _settingsStore.SaveState();
    }
}
