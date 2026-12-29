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
    internal Dictionary<string, CatalogSong> Songs { get; private set; } = [];
    internal int SavedCount => _queue?.LocalFiles.Count ?? 0;
    internal int RejectedCount => _queue?.Decisions.Count ?? 0;

    [ObservableProperty] private bool preparing = true;
    partial void OnPreparingChanged(bool value) => NotifyPage();

    public void SetLayout(bool archive)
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
    }

    private int ResultCount => Rows.Count;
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
    [ObservableProperty] private string status = "Открываем подборку…";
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

    public void Open()
    {
        if (_queue != null) return;
        _queue = new();
        Mode = Preferences.FilterMode is >= 0 and <= 4 ? Preferences.FilterMode : 4;
        Volume = Preferences.Volume ?? 65;
    }

    internal void ApplyCatalog(List<CatalogEntry> entries)
    {
        if (_queue == null || entries.Count == 0) return;
        var page = Page;
        var current = _queue.Current;
        var hadCatalog = Songs.Count > 0;
        var active = entries.Where(entry => entry.Active).ToList();
        Songs = active.ToDictionary(entry => entry.Song.Track.Key, entry => entry.Song);
        _revision++;
        _library = null;
        _queue = new MotherlandQueue
        {
            Current = current,
            Tracks = active.Select(entry => entry.Song.Track).ToList(),
            Decisions = active.Where(entry => entry.Rejected).ToDictionary(entry => entry.Song.Track.Key, _ => "skip"),
            LocalFiles = active.Where(entry => entry.LocalPath != null).ToDictionary(entry => entry.Song.Track.Key, entry => entry.LocalPath!)
        };
        Preparing = false;
        Refresh();
        if (hadCatalog) Page = Math.Min(page, PageCount);
    }

    internal void MarkUnavailable(string key)
    {
        if (_queue == null) return;
        var index = _queue.Tracks.FindIndex(track => track.Key == key);
        if (index < 0) return;
        _queue.Tracks[index] = _queue.Tracks[index] with { Available = false };
        Refresh();
    }

    private void SavePreferences()
    {
        try { _settings.SaveState(); }
        catch (Exception) { Status = "Не удалось сохранить настройки."; }
    }

    private bool SetDecision(string key, string choice)
    {
        if (_queue == null) return false;
        try
        {
            if (!Environment.GetCommandLineArgs().Contains("--preview"))
                CatalogLibrary.SetRejected(key, choice == "skip");
            if (choice == "reset") _queue.Decisions.Remove(key);
            else _queue.Decisions[key] = choice;
            return true;
        }
        catch (Exception)
        {
            Status = "Не удалось записать оценку.";
            return false;
        }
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
        if (!SetDecision(row.Key, row.SkipAction)) return;
        Refresh();
        Page = Math.Min(page, PageCount);
    }

    [RelayCommand]
    private async Task DecideAsync(string choice)
    {
        if (Selected == null || _queue == null || !Selected.CanReject) return;
        int index = Rows.IndexOf(Selected);
        if (!SetDecision(Selected.Key, choice)) return;
        var next = Mode is 0 or 4 && choice != "reset"
            ? Rows.Skip(index + 1).FirstOrDefault(t => t.Available) : null;
        if (next != null) PlaybackKey = _queue.Current = next.Key;
        Refresh();
        if (next != null && Play != null) await Play(next.Id);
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
        if (LocalSong != null || stillCurrent?.Invoke() == false || Play == null) return;
        var nextKey = _queue.NextPlayableKey(key, Rows.Select(row => row.Key), back ? !NewestFirst : NewestFirst);
        var next = Rows.FirstOrDefault(row => row.Key == nextKey);
        if (next == null) { Status = back ? "Начало списка" : "Конец списка"; return; }
        Selected = next;
        await Play(next.Id);
    }
}
