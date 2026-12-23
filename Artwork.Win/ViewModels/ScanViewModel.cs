using System.Collections.ObjectModel;
using Artwork.Core.Models;
using Artwork.Core.Services;
using Artwork.Win.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;

namespace Artwork.Win.ViewModels;

public partial class ScanViewModel : ObservableObject
{
    private readonly IScanWorkflowService _workflow;
    private readonly ISettingsStore _settingsStore;
    private readonly IDialogService _dialogs;
    private CancellationTokenSource? _textSaveCancellation;
    private bool _isReloading;

    public ObservableCollection<ScanResultItem> Results { get; } = [];
    public ObservableCollection<FolderOption> AvailableFolders { get; } = [];

    [ObservableProperty] private string musicFolder = string.Empty;
    [ObservableProperty] private string filenamePattern = string.Empty;
    [ObservableProperty] private FolderOption? selectedFolder;
    [ObservableProperty] private bool keepExistingFilename;
    [ObservableProperty] private bool keepExistingAlbum;
    [ObservableProperty] private bool albumArtistVariousArtists;
    [ObservableProperty] private int progressValue;
    [ObservableProperty] private string progressMessage = string.Empty;
    [ObservableProperty] private bool isBusy;

    public ScanViewModel(IScanWorkflowService workflow, ISettingsStore settingsStore, IDialogService dialogs)
    {
        _workflow = workflow;
        _settingsStore = settingsStore;
        _dialogs = dialogs;
        settingsStore.SettingsChanged += (_, _) =>
        {
            if (!_initialized) return;
            var oldFolder = MusicFolder;
            ReloadSettings();
            if (oldFolder != MusicFolder) _ = RefreshSongsAsync();
        };
    }

    private readonly FolderSongs _folderSongs = new();
    private string? _displayFolder;
    public SongCollection Songs { get; } = new("Выбери папку с музыкой.");

    [RelayCommand]
    private Task RefreshSongsAsync()
    {
        var folder = MusicFolder;
        bool sameFolder = _displayFolder == folder;
        _displayFolder = folder;
        return Songs.LoadAsync(string.IsNullOrWhiteSpace(folder) ? null :
            token => Task.Run(() => _folderSongs.ReadFolder(folder, token), token), sameFolder);
    }

    private bool _initialized;

    public void Initialize()
    {
        if (!_initialized)
        {
            _initialized = true;
            ReloadSettings();
        }
        _ = RefreshSongsAsync();
    }

    [RelayCommand]
    private void BrowseMusicFolder()
    {
        var selected = _dialogs.SelectFolder("Select music folder", MusicFolder);
        if (selected is null)
        {
            return;
        }

        _settingsStore.Current.MusicFolder = selected;
        _settingsStore.Current.CurrentFolder = string.Empty;
        _settingsStore.Save();
    }

    [RelayCommand]
    private Task ReportOnlyAsync() => RunAsync(false);

    [RelayCommand]
    private Task ScanAndEmbedAsync() => RunAsync(true);

    private async Task RunAsync(bool embedArtwork)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            SaveBoundSettings();
            var progress = new Progress<ScanProgress>(value =>
            {
                ProgressValue = value.Percentage;
                ProgressMessage = value.Message;
            });
            var rows = await _workflow.RunAsync(new ScanRequest(_settingsStore.Current, embedArtwork), progress);
            Results.Clear();
            foreach (var row in rows)
            {
                Results.Add(row);
            }

            if (!embedArtwork)
            {
                var completionMessage = rows.Count == 0
                    ? "Report complete. No files require attention."
                    : $"Report complete. Found {rows.Count} file{(rows.Count == 1 ? string.Empty : "s")} missing tags or artwork.";
                ProgressMessage = completionMessage;
                _dialogs.ShowMessage("Report complete", completionMessage);
            }
            else
            {
                var embeddedCount = rows.Count(row => string.Equals(row.Artwork, "✓ Embedded", StringComparison.Ordinal));
                var notFoundCount = rows.Count(row => string.Equals(row.Artwork, "Not found", StringComparison.OrdinalIgnoreCase));
                var errorCount = rows.Count(row => row.Artwork.StartsWith("Error:", StringComparison.OrdinalIgnoreCase));
                var skippedCount = rows.Count(row =>
                    row.Artwork.StartsWith("Skipped:", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(row.Artwork, "N/A", StringComparison.OrdinalIgnoreCase));
                var alreadyPresentCount = rows.Count(row => string.Equals(row.Artwork, "Yes", StringComparison.OrdinalIgnoreCase));
                var completionMessage = rows.Count == 0
                    ? "Scan and embed complete. No files required updates."
                    : BuildScanCompletionMessage(
                        rows,
                        embeddedCount,
                        alreadyPresentCount,
                        notFoundCount,
                        skippedCount,
                        errorCount);
                ProgressMessage = completionMessage;
                _dialogs.ShowMessage("Scan and embed complete", completionMessage);
            }
        }
        catch (Exception exception)
        {
            _dialogs.ShowMessage("Scan", exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string BuildScanCompletionMessage(
        IReadOnlyList<ScanResultItem> rows,
        int embeddedCount,
        int alreadyPresentCount,
        int notFoundCount,
        int skippedCount,
        int errorCount)
    {
        var summary = $"Scan and embed complete. Processed {rows.Count} files. " +
                      $"Embedded: {embeddedCount}. Already present: {alreadyPresentCount}. " +
                      $"Not found: {notFoundCount}. Skipped: {skippedCount}. Errors: {errorCount}.";

        var details = rows
            .Where(row =>
                string.Equals(row.Artwork, "Not found", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(row.Artwork, "N/A", StringComparison.OrdinalIgnoreCase) ||
                row.Artwork.StartsWith("Skipped:", StringComparison.OrdinalIgnoreCase) ||
                row.Artwork.StartsWith("Error:", StringComparison.OrdinalIgnoreCase))
            .Select(row => $"• {row.Filename}: {row.Artwork}")
            .ToList();

        if (details.Count == 0)
        {
            return summary;
        }

        const int maximumDetails = 12;
        var visibleDetails = details.Take(maximumDetails).ToList();
        if (details.Count > maximumDetails)
        {
            visibleDetails.Add($"• …and {details.Count - maximumDetails} more. See the Artwork column for all results.");
        }

        return summary + Environment.NewLine + Environment.NewLine +
               "Files not updated:" + Environment.NewLine +
               string.Join(Environment.NewLine, visibleDetails);
    }

    partial void OnFilenamePatternChanged(string value)
    {
        if (!_isReloading)
        {
            QueueTextSave();
        }
    }

    partial void OnKeepExistingFilenameChanged(bool value)
    {
        if (!_isReloading)
        {
            SaveBoundSettings();
        }
    }

    partial void OnKeepExistingAlbumChanged(bool value)
    {
        if (!_isReloading)
        {
            SaveBoundSettings();
        }
    }

    partial void OnAlbumArtistVariousArtistsChanged(bool value)
    {
        if (!_isReloading)
        {
            SaveBoundSettings();
        }
    }

    partial void OnSelectedFolderChanged(FolderOption? value)
    {
        if (_isReloading || value is null)
        {
            return;
        }

        var settings = _settingsStore.Current;
        settings.CurrentFolder = value.RelativePath;
        settings.AlbumName = ResolveSelectedAlbumName(value);
        Results.Clear();
        _settingsStore.Save();
    }

    private async void QueueTextSave()
    {
        _textSaveCancellation?.Cancel();
        _textSaveCancellation = new CancellationTokenSource();
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(3), _textSaveCancellation.Token);
            SaveBoundSettings();
        }
        catch (OperationCanceledException)
        {
            // A newer edit restarted the debounce interval.
        }
    }

    private void SaveBoundSettings()
    {
        var settings = _settingsStore.Current;
        settings.MusicFolder = MusicFolder;
        settings.FilenamePattern = FilenamePattern;
        settings.CurrentFolder = SelectedFolder?.RelativePath ?? string.Empty;
        settings.AlbumName = SelectedFolder is null ? settings.AlbumName : ResolveSelectedAlbumName(SelectedFolder);
        settings.KeepExistingFilename = KeepExistingFilename;
        settings.KeepExistingAlbum = KeepExistingAlbum;
        settings.AlbumArtistVariousArtists = AlbumArtistVariousArtists;
        _settingsStore.Save();
    }

    private void ReloadSettings()
    {
        _isReloading = true;
        var settings = _settingsStore.Current;
        MusicFolder = settings.MusicFolder;
        FilenamePattern = settings.FilenamePattern;
        KeepExistingFilename = settings.KeepExistingFilename;
        KeepExistingAlbum = settings.KeepExistingAlbum;
        AlbumArtistVariousArtists = settings.AlbumArtistVariousArtists;
        RefreshFolders(settings.CurrentFolder, settings.AlbumName);
        _isReloading = false;
    }

    private void RefreshFolders(string currentFolder, string legacyAlbumName)
    {
        AvailableFolders.Clear();
        SelectedFolder = null;
        if (string.IsNullOrWhiteSpace(MusicFolder) || !Directory.Exists(MusicFolder))
        {
            return;
        }

        var rootName = new DirectoryInfo(MusicFolder).Name;
        AvailableFolders.Add(new FolderOption(string.Empty, $"{rootName} (root)"));
        try
        {
            foreach (var directory in Directory.EnumerateDirectories(MusicFolder, "*", SearchOption.TopDirectoryOnly)
                         .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                var relativePath = Path.GetRelativePath(MusicFolder, directory);
                AvailableFolders.Add(new FolderOption(
                    relativePath,
                    Path.GetFileName(directory)));
            }
        }
        catch
        {
            // Keep the root option when part of the directory tree is inaccessible.
        }

        SelectedFolder = AvailableFolders.FirstOrDefault(option =>
            string.Equals(option.RelativePath, currentFolder, StringComparison.OrdinalIgnoreCase));
        SelectedFolder ??= AvailableFolders.FirstOrDefault(option =>
            !string.IsNullOrWhiteSpace(option.RelativePath) &&
            string.Equals(Path.GetFileName(option.RelativePath), legacyAlbumName, StringComparison.OrdinalIgnoreCase));
        SelectedFolder ??= AvailableFolders.FirstOrDefault();
    }

    private string ResolveSelectedAlbumName(FolderOption folder)
    {
        if (!string.IsNullOrWhiteSpace(folder.RelativePath))
        {
            return Path.GetFileName(folder.RelativePath);
        }

        return Directory.Exists(MusicFolder) ? new DirectoryInfo(MusicFolder).Name : _settingsStore.Current.AlbumName;
    }
}
