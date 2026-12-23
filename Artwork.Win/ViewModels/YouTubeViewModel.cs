using System.Collections.ObjectModel;
using System.IO;
using Artwork.Core.Models;
using Artwork.Core.Services;
using Artwork.Win.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Artwork.Win.ViewModels;

public partial class YouTubeViewModel : ObservableObject
{
    private readonly IYouTubeWorkflowService _workflow;
    private readonly ISettingsStore _settingsStore;
    private readonly IDialogService _dialogs;

    public ObservableCollection<PlaylistOption> Playlists { get; } = [];
    public ObservableCollection<YouTubeCandidateItem> Candidates { get; } = [];

    [ObservableProperty] private string musicFolder = "";
    [ObservableProperty] private bool folderAvailable;
    [ObservableProperty] private string folderStatus = "Проверяем…";
    private int _folderRevision;
    [ObservableProperty] private PlaylistOption? selectedPlaylist;
    private const string InitialHint = "Найди треки из медиатеки, которых ещё нет в плейлисте.";
    [ObservableProperty] private string matchHint = InitialHint;
    [ObservableProperty] private bool selectAll;
    [ObservableProperty] private int progressValue;
    [ObservableProperty] private string progressMessage = string.Empty;
    [ObservableProperty] private bool isProgressIndeterminate;
    [ObservableProperty] private bool isBusy;

    public YouTubeViewModel(
        IYouTubeWorkflowService workflow,
        ISettingsStore settingsStore,
        IDialogService dialogs)
    {
        _workflow = workflow;
        _settingsStore = settingsStore;
        _dialogs = dialogs;
        settingsStore.SettingsChanged += (_, _) =>
        {
            if (MusicFolder != settingsStore.Current.MusicFolder) _ = CheckFolderAsync();
        };
    }

    public async Task CheckFolderAsync()
    {
        var folder = _settingsStore.Current.MusicFolder;
        if (MusicFolder != folder)
        {
            MusicFolder = folder;
            MatchHint = InitialHint;
            Candidates.Clear();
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
        FolderAvailable = available;
        FolderStatus = string.IsNullOrWhiteSpace(folder) ? "Не выбрана" : available ? "Доступна" : "Недоступна";
    }

    public async Task EnsurePlaylistsLoadedAsync()
    {
        if (!_settingsStore.Current.YouTubeEnabled)
        {
            SelectedPlaylist = null;
            Playlists.Clear();
            Songs.Message = "Включи синхронизацию с YouTube Music в настройках.";
            return;
        }
        if (Playlists.Count == 0 && !IsBusy)
        {
            await LoadPlaylistsAsync();
        }
    }

    [RelayCommand]
    private Task RefreshPlaylistsAsync() => Task.WhenAll(LoadPlaylistsAsync(), CheckFolderAsync());

    [RelayCommand]
    private async Task DiscoverAsync()
    {
        if (IsBusy)
        {
            return;
        }

        await CheckFolderAsync();
        if (!FolderAvailable) return;
        SavePlaylist();
        var sourceFolder = MusicFolder;
        var sourcePlaylist = SelectedPlaylist?.Id;
        IsBusy = true;
        try
        {
            var results = await _workflow.DiscoverAsync(
                _settingsStore.Current,
                CreateProgress());
            if (sourceFolder != MusicFolder || sourcePlaylist != SelectedPlaylist?.Id) return;
            MatchHint = results.Count == 0 ? "Нет новых треков для добавления." : InitialHint;
            Candidates.Clear();
            SelectAll = false;
            foreach (var candidate in results)
            {
                Candidates.Add(candidate);
            }
        }
        catch (Exception exception)
        {
            _dialogs.ShowMessage("YouTube Music", exception.Message);
        }
        finally
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
        }
    }

    [RelayCommand]
    private async Task AddSelectedAsync()
    {
        if (IsBusy)
        {
            return;
        }

        await CheckFolderAsync();
        if (!FolderAvailable) return;
        IsBusy = true;
        try
        {
            var results = await _workflow.AddSelectedAsync(
                _settingsStore.Current,
                Candidates.ToList(),
                CreateProgress());
            var completedIds = results
                .Where(item => item.Outcome is YouTubePlaylistAddOutcome.Added or YouTubePlaylistAddOutcome.AlreadyPresent)
                .Select(item => item.VideoId)
                .ToHashSet(StringComparer.Ordinal);
            foreach (var candidate in Candidates.Where(item => completedIds.Contains(item.RemoteUri)).ToList())
            {
                Candidates.Remove(candidate);
            }

            if (completedIds.Count > 0) await LoadSongsAsync();
            if (Candidates.Count == 0) MatchHint = "Нет новых треков для добавления.";
            var failed = results.Where(item => item.Outcome == YouTubePlaylistAddOutcome.Failed).ToList();
            if (failed.Count == 0)
            {
                var added = results.Count(item => item.Outcome == YouTubePlaylistAddOutcome.Added);
                var alreadyPresent = results.Count(item => item.Outcome == YouTubePlaylistAddOutcome.AlreadyPresent);
                _dialogs.Notify($"YouTube Music обновлён. Добавлено {added}, уже в плейлисте {alreadyPresent}.");
            }
            else
            {
                var details = failed.Take(10).Select(item =>
                {
                    var candidate = Candidates.FirstOrDefault(value =>
                        string.Equals(value.RemoteUri, item.VideoId, StringComparison.Ordinal));
                    return $"• {candidate?.File ?? item.VideoId}: {item.Error}";
                });
                var additional = failed.Count > 10
                    ? $"{Environment.NewLine}• …and {failed.Count - 10} more."
                    : string.Empty;
                _dialogs.ShowMessage(
                    "YouTube Music update completed with errors",
                    $"The batch continued after individual failures. Successful: {results.Count - failed.Count}. Failed: {failed.Count}." +
                    Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, details) + additional);
            }
        }
        catch (Exception exception)
        {
            _dialogs.ShowMessage("YouTube Music", exception.Message);
        }
        finally
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
        }
    }

    public SongCollection Songs { get; } = new("Выбери плейлист или войди в YouTube через настройки.");

    partial void OnSelectedPlaylistChanged(PlaylistOption? value)
    {
        SavePlaylist();
        MatchHint = InitialHint;
        Candidates.Clear();
        SelectAll = false;
        _ = LoadSongsAsync();
    }

    internal string PlaylistId => _settingsStore.Current.YouTubePlaylistId;
    internal string PlaylistName => _settingsStore.Current.YouTubePlaylistName;
    internal Task<IReadOnlyList<YouTubePlaylistEntry>> ReadPlaylistAsync(CancellationToken token) =>
        _workflow.GetTracksAsync(_settingsStore.Current, token);

    internal Task RemoveEntryAsync(YouTubePlaylistEntry entry, CancellationToken token) =>
        _workflow.RemoveEntryAsync(_settingsStore.Current, entry, token);

    internal Task LoadSongsAsync() => Songs.LoadAsync(SelectedPlaylist == null ? null : async token =>
    {
        var tracks = await _workflow.GetTracksAsync(_settingsStore.Current, token);
        return tracks.Select((track, i) => SongItem.FromVideo(i + 1, track.VideoId, track.Title, track.Channel)).ToArray();
    });

    partial void OnSelectAllChanged(bool value)
    {
        foreach (var candidate in Candidates.Where(item => item.CanSelect))
        {
            candidate.IsSelected = value;
        }
        OnPropertyChanged(nameof(Candidates));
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
            ProgressMessage = "Загружаем плейлисты…";
            if (Songs.Items.Length == 0) Songs.Message = ProgressMessage;
            IsProgressIndeterminate = true;
            var playlists = await _workflow.GetPlaylistsAsync(_settingsStore.Current);
            SelectedPlaylist = null;
            Playlists.Clear();
            foreach (var playlist in playlists)
            {
                Playlists.Add(playlist);
            }

            SelectedPlaylist = Playlists.FirstOrDefault(item => item.Id == _settingsStore.Current.YouTubePlaylistId)
                ?? Playlists.FirstOrDefault();
            if (Playlists.Count == 0) Songs.Message = "Нет доступных плейлистов.";
            ProgressMessage = Playlists.Count == 0 ? "No editable playlists found." : string.Empty;
        }
        catch (Exception exception)
        {
            ProgressMessage = exception.Message;
            Songs.Message = "Не удалось загрузить плейлисты. Проверь вход в YouTube.";
        }
        finally
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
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

        _settingsStore.Current.YouTubePlaylistId = SelectedPlaylist.Id;
        _settingsStore.Current.YouTubePlaylistName = SelectedPlaylist.Name;
        _settingsStore.Save();
    }
}
