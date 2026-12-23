using Artwork.Core.Configuration;
using Artwork.Core.Models;
using Artwork.Core.Services;
using Artwork.Win.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Net.Http;

namespace Artwork.Win.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsStore _settingsStore;
    private readonly IDialogService _dialogs;
    private readonly IScanWorkflowService _scan;
    [ObservableProperty] private string filenamePattern = "";
    [ObservableProperty] private bool keepExistingAlbum;
    [ObservableProperty] private bool albumArtistVariousArtists;
    [ObservableProperty] private string scanStatus = "";
    private readonly IHttpClientFactory _httpClientFactory;

    [ObservableProperty] private string musicFolder = string.Empty;
    [ObservableProperty] private int artworkSize;
    [ObservableProperty] private int jpegQuality;
    [ObservableProperty] private bool editingFolder;
    [ObservableProperty] private bool editingMp3;
    [ObservableProperty] private bool editingYouTube;
    [ObservableProperty] private string youTubeClientId = string.Empty;
    [ObservableProperty] private string youTubeClientSecret = string.Empty;
    [ObservableProperty] private string youTubeRefreshToken = string.Empty;
    [ObservableProperty] private string youTubeRedirectUri = string.Empty;
    [ObservableProperty] private bool isBusy;

    public SettingsViewModel(ISettingsStore settingsStore, IDialogService dialogs, IHttpClientFactory httpClientFactory, IScanWorkflowService scan)
    {
        _scan = scan;
        _settingsStore = settingsStore;
        _dialogs = dialogs;
        _httpClientFactory = httpClientFactory;
        LoadFromSettings();
        // Playlist selection also writes the store. Keep unsaved form edits intact.
        PropertyChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void ToggleFolderEditor()
    {
        if (EditingFolder) MusicFolder = _settingsStore.Current.MusicFolder;
        EditingFolder = !EditingFolder;
    }

    [RelayCommand]
    private void StepArtworkSize(string direction)
    {
        ArtworkSize = Math.Clamp(ArtworkSize + (direction == "up" ? 50 : -50), 64, 4096);
    }

    [RelayCommand]
    private void BrowseMusicFolder()
    {
        var selected = _dialogs.SelectFolder("Выбери папку музыки", MusicFolder);
        if (selected is not null)
        {
            MusicFolder = selected;
        }
    }

    internal const string SavedMessage = "Настройки сохранены";

    private bool CanSave()
    {
        var saved = _settingsStore.Current;
        return !IsBusy && (MusicFolder != saved.MusicFolder || FilenamePattern != saved.FilenamePattern ||
            KeepExistingAlbum != saved.KeepExistingAlbum || AlbumArtistVariousArtists != saved.AlbumArtistVariousArtists ||
            ArtworkSize != saved.ArtworkSize || JpegQuality != saved.JpegQuality ||
            YouTubeClientId != saved.YouTubeClientId ||
            YouTubeClientSecret != saved.YouTubeClientSecret || YouTubeRefreshToken != saved.YouTubeRefreshToken ||
            YouTubeRedirectUri != saved.YouTubeRedirectUri);
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        if (!Validate())
        {
            return;
        }

        CopyToSettings();
        _settingsStore.Save();
        EditingFolder = EditingYouTube = EditingMp3 = false;
        SaveCommand.NotifyCanExecuteChanged();
        _dialogs.Notify(SavedMessage);
    }

    [RelayCommand]
    private async Task AuthorizeYouTubeAsync()
    {
        if (IsBusy || !ValidateYouTube())
        {
            return;
        }

        IsBusy = true;
        try
        {
            var temporarySettings = CreateTemporarySettings();
            var authentication = new YouTubeAuthService(_httpClientFactory.CreateClient(), temporarySettings);
            YouTubeRefreshToken = await authentication.AcquireRefreshTokenAsync();
            Save();
            _dialogs.Notify("Вход в YouTube выполнен. Можно открыть плейлисты.");
        }
        catch (OperationCanceledException)
        {
            _dialogs.ShowMessage("Вход в YouTube", "Время ожидания истекло. Нажми «Войти в YouTube» ещё раз.");
        }
        catch (Exception exception)
        {
            _dialogs.ShowMessage("Вход в YouTube", exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CheckFilesAsync()
    {
        if (IsBusy || !ValidateFileOptions()) return;
        var options = CreateTemporarySettings();
        if (!System.IO.Directory.Exists(options.MusicFolder))
        {
            ScanStatus = "Папка недоступна.";
            return;
        }
        IsBusy = true;
        ScanStatus = "Проверяем MP3…";
        try
        {
            var rows = await _scan.RunAsync(new ScanRequest(options, false));
            if (rows.Count == 0)
            {
                ScanStatus = "Пропусков в тегах и обложках не найдено.";
                return;
            }
            var files = rows.Where(row => !row.Artwork.StartsWith("Error:", StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(row.Title) && !string.IsNullOrWhiteSpace(row.Artist)).ToArray();
            ScanStatus = $"Требуют проверки: {rows.Count}. Можно обработать: {files.Length}.";
            var details = string.Join(Environment.NewLine, rows.Select(row => row.Filename +
                (files.Contains(row) ? "" : " (пропуск)")));
            if (!_dialogs.ShowMessage("Проверка MP3", options.MusicFolder + "\n\n" + details +
                (files.Length > 0 ? "\n\nЗаполнить теги и найти недостающие обложки для этих файлов?" : ""), files.Length > 0)
                || files.Length == 0) return;
            ScanStatus = "Обновляем теги и обложки…";
            var approved = files.Select(file => file.FilePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var result = await _scan.RunAsync(new ScanRequest(options, true, approved));
            int errors = result.Count(row => row.Artwork.StartsWith("Error:", StringComparison.Ordinal));
            int missing = result.Count(row => row.Artwork == "Not found");
            ScanStatus = $"Обработано: {result.Count - errors}. Без обложки: {missing}. Ошибок: {errors}.";
        }
        catch (Exception) { ScanStatus = "Не удалось обработать MP3. Проверь доступ к папке."; }
        finally { IsBusy = false; }
    }

    private bool Validate()
    {
        var saved = _settingsStore.Current;
        bool connectionChanged = YouTubeClientId != saved.YouTubeClientId ||
            YouTubeClientSecret != saved.YouTubeClientSecret || YouTubeRedirectUri != saved.YouTubeRedirectUri;
        return ValidateFileOptions() && (!connectionChanged || ValidateYouTube());
    }

    private bool ValidateFileOptions()
    {
        if (ArtworkSize is < 64 or > 4096)
        {
            _dialogs.ShowMessage("Обложка", "Укажи размер от 64 до 4096 пикселей.");
            return false;
        }

        if (JpegQuality is < 1 or > 100)
        {
            _dialogs.ShowMessage("Обложка", "Выбери качество JPEG от 1 до 100 %.");
            return false;
        }

        if (!FilenamePattern.Contains("%artist%", StringComparison.OrdinalIgnoreCase) ||
            !FilenamePattern.Contains("%title%", StringComparison.OrdinalIgnoreCase))
        {
            _dialogs.ShowMessage("Шаблон имени", "Добавь в шаблон %artist% и %title%.");
            return false;
        }
        return true;
    }

    private bool ValidateYouTube()
    {
        if (string.IsNullOrWhiteSpace(YouTubeClientId) || string.IsNullOrWhiteSpace(YouTubeClientSecret))
        {
            _dialogs.ShowMessage("YouTube Music", "Нажми «Изменить» и укажи ID и секрет клиента Google.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(YouTubeRedirectUri) ||
            !Uri.TryCreate(YouTubeRedirectUri, UriKind.Absolute, out var redirectUri) ||
            !string.Equals(redirectUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            _dialogs.ShowMessage("YouTube Music", "Проверь локальный адрес возврата для входа в Google.");
            return false;
        }

        return true;
    }

    private void LoadFromSettings()
    {
        var settings = _settingsStore.Current;
        MusicFolder = settings.MusicFolder;
        LoadMp3Settings();
        LoadYouTubeSettings();
    }

    [RelayCommand]
    private void ToggleMp3Editor()
    {
        if (EditingMp3)
        {
            LoadMp3Settings();
            // Reset invalid text even if the numeric source never changed.
            OnPropertyChanged(nameof(ArtworkSize));
            OnPropertyChanged(nameof(JpegQuality));
        }
        EditingMp3 = !EditingMp3;
    }

    private void LoadMp3Settings()
    {
        var settings = _settingsStore.Current;
        FilenamePattern = settings.FilenamePattern;
        KeepExistingAlbum = settings.KeepExistingAlbum;
        AlbumArtistVariousArtists = settings.AlbumArtistVariousArtists;
        ArtworkSize = settings.ArtworkSize;
        JpegQuality = settings.JpegQuality;
    }

    [RelayCommand]
    private void ToggleYouTubeEditor()
    {
        if (EditingYouTube) LoadYouTubeSettings();
        EditingYouTube = !EditingYouTube;
    }

    private void LoadYouTubeSettings()
    {
        var settings = _settingsStore.Current;
        YouTubeClientId = settings.YouTubeClientId;
        YouTubeClientSecret = settings.YouTubeClientSecret;
        YouTubeRefreshToken = settings.YouTubeRefreshToken;
        YouTubeRedirectUri = settings.YouTubeRedirectUri;
    }

    private void CopyToSettings()
    {
        var settings = _settingsStore.Current;
        settings.MusicFolder = MusicFolder;
        settings.FilenamePattern = FilenamePattern;
        settings.KeepExistingAlbum = KeepExistingAlbum;
        settings.AlbumArtistVariousArtists = AlbumArtistVariousArtists;
        settings.ArtworkSize = ArtworkSize;
        settings.JpegQuality = JpegQuality;
        settings.YouTubeClientId = YouTubeClientId;
        settings.YouTubeClientSecret = YouTubeClientSecret;
        settings.YouTubeRefreshToken = YouTubeRefreshToken;
        settings.YouTubeRedirectUri = YouTubeRedirectUri;
    }

    private AppSettings CreateTemporarySettings()
    {
        var current = _settingsStore.Current;
        return new AppSettings
        {
            MusicFolder = MusicFolder,
            ArtworkSize = ArtworkSize,
            JpegQuality = JpegQuality,
            AlbumName = current.AlbumName,
            FilenamePattern = FilenamePattern,
            KeepExistingAlbum = KeepExistingAlbum,
            AlbumArtistVariousArtists = AlbumArtistVariousArtists,
            YouTubeClientId = YouTubeClientId,
            YouTubeClientSecret = YouTubeClientSecret,
            YouTubeRefreshToken = YouTubeRefreshToken,
            YouTubePlaylistName = current.YouTubePlaylistName,
            YouTubePlaylistId = current.YouTubePlaylistId,
            YouTubeRedirectUri = YouTubeRedirectUri,
            YouTubeScopes = current.YouTubeScopes
        };
    }
}
