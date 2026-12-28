using System.IO;
using Artwork.Core.Models;
using Artwork.Core.Services;
using Artwork.Win.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Artwork.Win.ViewModels;

public sealed partial class PlayerRow(MotherlandTrack track, int number, string? choice, string? localPath) : ObservableObject
{
    public MotherlandTrack Track { get; } = track;
    public int Number { get; } = number;
    public string? Choice { get; } = choice;
    public string? LocalPath { get; } = localPath;
    [ObservableProperty] private System.Windows.Media.Imaging.BitmapSource? thumbnail;
    public string Id => Track.Id;
    public string Key => Track.Key;
    public string Label => Track.Label;
    public string Artist => Track.Artist;
    public string Title => Track.Title;
    public string Duration => SongItem.FormatDuration(Track.Seconds);
    public bool Available => Track.Available;
    public string SaveHint => LocalPath != null ? "Управление треком в медиатеке и YouTube Music" : "Одобрить и сохранить MP3 · 320 кбит/с";
    public bool CanReject => LocalPath == null;
    public string SkipAction => Choice == "skip" ? "reset" : "skip";
    public string SkipLabel => Choice == "skip" ? "Вернуть" : "Отклонить";
    public string RowSkipHint => CanReject && Choice != "skip" ? "Отклонить" : SkipHint;
    public string SkipHint => !CanReject ? "Трек уже сохранён в папке музыки" : Choice == "skip" ? "Отменить отклонение" : "Отклонить и перейти к следующему треку";
    public string State => LocalPath != null ? "Одобрено" : !Available ? "Недоступен" : Choice == "skip" ? "Отклонено" : "";
}

public partial class MotherlandViewModel : ObservableObject
{
    [ObservableProperty] private bool? vkAvailable;
    [ObservableProperty] private bool? vpnAvailable;
    [ObservableProperty] private string connection = "";
    [ObservableProperty] private bool openConnection;

    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork", "MotherlandBest.json");
    private readonly IDialogService _dialogs;
    private MotherlandQueue? _queue;
    [ObservableProperty] private int mode = 4;
    [ObservableProperty] private bool newestFirst = true;
    [ObservableProperty] private int page = 1;
    [ObservableProperty] private int volume = 65;
    public const int StudioSize = 15;
    public const int ArchiveSize = 24;
    public int Size { get; private set; } = StudioSize;
    internal Artwork.Core.Configuration.AppSettings Preferences => _settings.Current;
    internal bool MatchesCache(MotherlandBatch batch) => _queue?.HasMatchingPrefix(batch) == true;

    internal int RequiredRows(IEnumerable<PlayerRow> items)
    {
        if (_queue == null) return 0;
        var keys = items.Select(row => row.Key).ToHashSet();
        return _queue.Tracks.FindLastIndex(track => keys.Contains(track.Key)) + 1;
    }

    public int ResumeCount
    {
        get
        {
            if (Loaded > 0 && Loaded == Total) return Math.Max(Size, RequiredRows(Rows.Skip((Page - 1) * Size).Take(Size)));
            if (Mode != 4) return Math.Max(Size, Total);
            var key = Preferences.Playback?.VkKey ?? _queue?.Current;
            int index = _queue?.Tracks.FindIndex(t => t.Key == key) ?? -1;
            return (index / Size + 1) * Size;
        }
    }

    [ObservableProperty] private bool preparing = true;
    partial void OnPreparingChanged(bool value) => NotifyPage();

    public async Task SetLayoutAsync(bool archive)
    {
        int size = archive ? ArchiveSize : StudioSize;
        if (Size == size) return;
        int start = (Page - 1) * Size;
        int index = (Selected?.Number ?? 0) - 1;
        int anchor = index >= start && index < start + Size ? index : start;
        Size = size;
        int page = anchor / size + 1;
        if (Page == page) NotifyPage();
        else Page = page;
        if (Mode == 4 && Query.Length == 0 && Loaded < Math.Min(page * size, Total) && LoadThrough != null)
        {
            await LoadThrough(Math.Min(page * size, Total));
            if (Size == size && Mode == 4 && Query.Length == 0 && anchor < Rows.Count) Page = page;
        }
    }
    public int Loaded => _queue?.Tracks.Count ?? 0;
    public int Total => _queue?.Total ?? 0;
    private int ResultCount => Mode == 4 && Query.Length == 0 ? Math.Max(Total, Rows.Count) : Rows.Count;
    public int PageCount => Math.Max(1, (ResultCount + Size - 1) / Size);
    public string Summary => Preparing || Rows.Count == 0 ? "" :
        $"{(Page - 1) * Size + 1}–{Math.Min(Page * Size, Rows.Count)} из {ResultCount}";
    public string PageLabel => $"Страница {Page} из {PageCount}";
    public IEnumerable<PlaylistPage> Navigation => PlaylistPage.Navigation(Page, PageCount);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < PageCount;
    public IEnumerable<PlayerRow> VisibleRows => Preparing ? [] : Rows.Skip((Page - 1) * Size).Take(Size);
    partial void OnPageChanged(int value) => NotifyPage();
    private CancellationTokenSource? _volumeChange;

    partial void OnVolumeChanged(int value)
    {
        if (_queue == null) return;
        if (Preferences.Volume == value) return;
        Preferences.Volume = value;
        _ = SaveVolumeAfterDragAsync();
    }

    private async Task SaveVolumeAfterDragAsync()
    {
        _volumeChange?.Cancel();
        using var change = new CancellationTokenSource();
        _volumeChange = change;
        try
        {
            await Task.Delay(350, change.Token);
            SavePreferences();
        }
        catch (OperationCanceledException) when (change.IsCancellationRequested) { }
        finally { if (_volumeChange == change) _volumeChange = null; }
    }

    internal void CancelVolumeDelay() => _volumeChange?.Cancel();

    private void NotifyPage()
    {
        OnPropertyChanged(nameof(VisibleRows));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(Navigation));
        OnPropertyChanged(nameof(HasPrevious));
        OnPropertyChanged(nameof(HasNext));
        OnPropertyChanged(nameof(Summary));
    }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NowPlaying))]
    private PlayerRow? selected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NowPlaying))]
    private SongItem? localSong;

    public object? NowPlaying => (object?)LocalSong ?? Selected;
    internal Action<SongItem>? PreviewYouTube { get; set; }
    internal Action<SongItem>? PlayLocal { get; set; }
    internal Action<string>? LocalTransport { get; set; }
    [ObservableProperty] private List<PlayerRow> rows = [];
    [ObservableProperty] private string status = "Открываем VK…";
    [ObservableProperty] private string query = "";
    public string SortLabel => NewestFirst ? "↓  Сначала новые" : "↑  Сначала старые";
    partial void OnQueryChanged(string value) => Refresh();
    [RelayCommand]
    private async Task ToggleAsync()
    {
        if (LocalSong != null) LocalTransport?.Invoke("toggle");
        else if (Selected != null && Play != null) await Play(Selected.Id);
    }

    private Task<LocalMusicIndex>? _library;
    private readonly SemaphoreSlim _lookup = new(1);
    private int _revision;

    public async Task MatchFilesAsync(bool rescan = false)
    {
        if (_queue == null) return;
        var revision = ++_revision;
        var folder = MusicFolder;
        if (rescan || _library == null) _library = Task.Run(() => LocalMusicIndex.Scan(folder));
        var tracks = _queue.Tracks.ToArray();
        await _lookup.WaitAsync();
        try
        {
            if (revision != _revision) return;
            var index = await _library;
            var matches = await Task.Run(() =>
            {
                var result = new Dictionary<string, string>();
                foreach (var track in tracks)
                    if (index.Find(track) is { } path) result[track.Key] = path;
                return result;
            });
            if (revision != _revision) return;
            if (matches.Count == _queue.LocalFiles.Count && matches.All(x => _queue.LocalFiles.GetValueOrDefault(x.Key) == x.Value)) return;
            _queue.LocalFiles = matches;
            var pageBefore = Page;
            Refresh();
            Page = Math.Min(pageBefore, PageCount);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = "Не удалось проверить музыкальную папку.";
            _library = null;
        }
        finally { _lookup.Release(); }
    }

    public void Notify(string message) => _dialogs.Notify(message);

    public Func<int, Task>? LoadThrough { get; set; }

    public Func<string, Task>? Play { get; set; }

    private readonly ISettingsStore _settings;
    public string MusicFolder => _settings.Current.MusicFolder;

    public MotherlandViewModel(IDialogService dialogs, ISettingsStore settings)
    {
        _settings = settings;
        var watchedFolder = MusicFolder;
        settings.SettingsChanged += (_, _) =>
        {
            if (watchedFolder == MusicFolder) return;
            watchedFolder = MusicFolder;
            OnPropertyChanged(nameof(MusicFolder));
        };
        _dialogs = dialogs;
    }

    internal static Task<MotherlandQueue?> ReadSnapshotAsync(string folder) => Task.Run<MotherlandQueue?>(() =>
    {
        try
        {
            var queue = MotherlandQueue.Load(PathName);
            if (queue.Tracks.Count == 0) return queue;
            var index = LocalMusicIndex.Scan(folder);
            foreach (var track in queue.Tracks)
                if (index.Find(track) is { } path) queue.LocalFiles[track.Key] = path;
            return queue;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or
            System.Text.Json.JsonException or InvalidDataException)
        {
            // Let the normal open path handle an unavailable cache.
            return null;
        }
    });

    public void Open(MotherlandQueue? snapshot = null)
    {
        if (_queue != null) return;
        try
        {
            _queue = snapshot ?? MotherlandQueue.Load(PathName);
            var oldFile = Path.Combine(Path.GetDirectoryName(PathName)!, "Motherland.json");
            if (!File.Exists(PathName) && File.Exists(oldFile))
                _queue.Decisions = MotherlandQueue.Load(oldFile).Decisions;
            var savedMode = Preferences.FilterMode is >= 0 and <= 4 ? Preferences.FilterMode : 4;
            if (Mode == savedMode) Refresh();
            else Mode = savedMode;
            if (Preferences.Volume == null)
            {
                Preferences.Volume = _queue.Volume ?? 65;
                SavePreferences();
            }
            Volume = Preferences.Volume.Value;
            _queue.Volume = null;
            if (snapshot != null && Loaded > 0 && (Mode == 4 || Loaded == Total)) Preparing = false;
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    internal void RememberCatalog(bool open, int filter)
    {
        if (Preferences.YandexCatalog == open && Preferences.CatalogFilter == filter) return;
        Preferences.YandexCatalog = open;
        Preferences.CatalogFilter = filter;
        SavePreferences();
    }

    private void SavePreferences()
    {
        try { _settings.SaveState(); }
        catch (Exception) { Status = "Не удалось сохранить настройки."; }
    }

    private void Save()
    {
        if (Environment.GetCommandLineArgs().Contains("--preview")) return;
        try { _queue?.Save(PathName); }
        catch (Exception ex) { _dialogs.ShowMessage("Queue could not be saved", ex.Message); }
    }

    public async Task ImportAsync(MotherlandBatch source)
    {
        if (_queue == null) return;
        var batch = source.Tracks;
        if (batch.Count == 0)
        {
            Status = "VK не вернул треки. Проверь подключение.";
            return;
        }
        var remembered = _queue.Tracks.ToLookup(t => t.Key);
        for (var i = 0; i < batch.Count; i++)
        {
            var cached = remembered[batch[i].Key].FirstOrDefault();
            if (cached?.Seconds > 0 && cached.Key == _queue.Current)
                batch[i] = batch[i] with { Seconds = cached.Seconds };
        }
        var blocked = _queue.Tracks.Where(t => !t.Available).Select(t => t.MatchKey).ToHashSet();
        var restored = batch.Count(t => t.Available && blocked.Contains(t.MatchKey));
        _queue.Merge(batch, source.OldestFirst);
        // A rotating playlist must never retain stale entries from the community library.
        _queue.Tracks = batch;
        _queue.Total = Math.Max(batch.Count, source.Total);
        await MatchFilesAsync();
        Refresh();
        Save();
        Status = restored > 0 ? $"Стали доступны ещё {restored}." : "";
    }

    partial void OnNewestFirstChanged(bool value) { OnPropertyChanged(nameof(SortLabel)); Refresh(); }

    partial void OnModeChanged(int value)
    {
        if (_queue != null && Preferences.FilterMode != value)
        {
            Preferences.FilterMode = value;
            SavePreferences();
        }
        Refresh();
    }

    partial void OnSelectedChanged(PlayerRow? value)
    {
        if (_queue == null || value == null || value.Number == 0) return;
        Page = (value.Number - 1) / Size + 1;
        if (Mode is not (0 or 4) || _queue.Current == value.Key) return;
        _queue.Current = value.Key;
        Save();
    }

    internal string? PlaybackKey { get; set; }

    internal PlayerRow? PlaybackRow(string key)
    {
        var row = Rows.FirstOrDefault(t => t.Key == key);
        if (row != null || _queue == null) return row;
        var track = _queue.Tracks.FirstOrDefault(t => t.Key == key);
        return track == null ? null : new PlayerRow(track, 0, _queue.Decisions.GetValueOrDefault(key), _queue.LocalFiles.GetValueOrDefault(key));
    }

    private void Refresh()
    {
        if (_queue == null) return;
        var key = Mode is 0 or 4 ? _queue.Current : Selected?.Key;
        var query = Query.Trim();
        var tracks = _queue.Filter(Mode).Where(t => query.Length == 0 || t.Label.Contains(query, StringComparison.CurrentCultureIgnoreCase));
        Rows = (NewestFirst ? tracks : tracks.Reverse())
            .Select((t, i) => new PlayerRow(t, i + 1, _queue.Decisions.GetValueOrDefault(t.Key), _queue.LocalFiles.GetValueOrDefault(t.Key))).ToList();
        Selected = (PlaybackKey != null ? PlaybackRow(PlaybackKey) : null) ?? Rows.FirstOrDefault(t => t.Key == key) ?? Rows.FirstOrDefault();
        int page = Selected == null ? 1 : Selected.Number == 0 ? Math.Min(Page, PageCount) : (Selected.Number - 1) / Size + 1;
        if (Page == page) NotifyPage();
        else Page = page;
    }

    [RelayCommand]
    private async Task RejectRowAsync(PlayerRow row)
    {
        if (_queue == null || !row.CanReject || !Rows.Contains(row)) return;
        if (row.Key == Selected?.Key)
        {
            await DecideCommand.ExecuteAsync(row.SkipAction);
            return;
        }

        int page = Page;
        if (row.SkipAction == "reset") _queue.Decisions.Remove(row.Key);
        else _queue.Decisions[row.Key] = "skip";
        Refresh();
        Page = Math.Min(page, PageCount);
        Save();
    }

    [RelayCommand]
    private async Task DecideAsync(string choice)
    {
        if (Selected == null || _queue == null || !Selected.CanReject) return;
        int index = Rows.IndexOf(Selected);
        if (choice == "reset") _queue.Decisions.Remove(Selected.Key);
        else _queue.Decisions[Selected.Key] = choice;
        if (choice != "reset") await LoadNextIfNeeded(index);
        var next = Mode is 0 or 4 && choice != "reset"
            ? Rows.Skip(index + 1).FirstOrDefault(t => t.Available) : null;
        if (next != null) PlaybackKey = _queue.Current = next.Key;
        Refresh();
        Save();
        if (next != null && Play != null) await Play(next.Id);
    }

    private async Task LoadNextIfNeeded(int index)
    {
        if (Mode != 4 || !NewestFirst || Query.Length != 0 || LoadThrough == null) return;
        if (Loaded < Total && !Rows.Skip(index + 1).Any(t => t.Available))
            await LoadThrough(Math.Min(Total, Loaded + Size));
    }

    internal Task AdvanceAfterApprovalAsync(string key, string path)
    {
        if (_queue == null || Mode != 0 || LocalSong != null || Selected?.Key != key || PlaybackKey != key ||
            !string.Equals(Path.GetDirectoryName(path), Path.TrimEndingDirectorySeparator(MusicFolder), StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(path)) return Task.CompletedTask;

        // The file watcher may run before or after export completes. Only the save action advances playback.
        if (!_queue.LocalFiles.ContainsKey(key))
        {
            _queue.LocalFiles[key] = path;
            Refresh();
        }
        return MoveFromAsync(key, false);
    }

    internal Task AdvanceAfterEndAsync(string key, Func<bool> stillCurrent) =>
        MoveFromAsync(key, false, stillCurrent);

    [RelayCommand]
    private async Task MoveAsync(string direction)
    {
        if (LocalSong != null) LocalTransport?.Invoke(direction);
        else if (Selected != null) await MoveFromAsync(Selected.Key, direction == "back");
    }

    private async Task MoveFromAsync(string key, bool back, Func<bool>? stillCurrent = null)
    {
        if (_queue == null || Play == null) return;
        var index = Rows.FindIndex(row => row.Key == key);
        if (!back && index >= 0) await LoadNextIfNeeded(index);
        if (LocalSong != null || stillCurrent?.Invoke() == false || Play == null) return;
        var nextKey = _queue.NextPlayableKey(key, Rows.Select(row => row.Key), back ? !NewestFirst : NewestFirst);
        var next = Rows.FirstOrDefault(row => row.Key == nextKey);
        if (next == null) { Status = back ? "Начало списка" : "Конец списка"; return; }
        Selected = next;
        await Play(next.Id);
    }
}
