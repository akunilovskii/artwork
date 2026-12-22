using Artwork.Core.Configuration;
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
    private readonly IHttpClientFactory _httpClientFactory;

    [ObservableProperty] private string musicFolder = string.Empty;
    [ObservableProperty] private int artworkSize;
    [ObservableProperty] private int jpegQuality;
    [ObservableProperty] private bool youTubeEnabled;
    [ObservableProperty] private string youTubeClientId = string.Empty;
    [ObservableProperty] private string youTubeClientSecret = string.Empty;
    [ObservableProperty] private string youTubeRefreshToken = string.Empty;
    [ObservableProperty] private string youTubeRedirectUri = string.Empty;
    [ObservableProperty] private bool isBusy;

    public SettingsViewModel(ISettingsStore settingsStore, IDialogService dialogs, IHttpClientFactory httpClientFactory)
    {
        _settingsStore = settingsStore;
        _dialogs = dialogs;
        _httpClientFactory = httpClientFactory;
        LoadFromSettings();
        settingsStore.SettingsChanged += (_, _) => LoadFromSettings();
    }

    [RelayCommand]
    private void BrowseMusicFolder()
    {
        var selected = _dialogs.SelectFolder("Select music folder", MusicFolder);
        if (selected is not null)
        {
            MusicFolder = selected;
        }
    }

    internal const string SavedMessage = "Настройки сохранены";

    [RelayCommand]
    private void Save()
    {
        if (!Validate())
        {
            return;
        }

        CopyToSettings();
        _settingsStore.Save();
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

    private bool Validate()
    {
        if (ArtworkSize is < 64 or > 4096)
        {
            _dialogs.ShowMessage("Settings", "Artwork size must be between 64 and 4096.");
            return false;
        }

        if (JpegQuality is < 1 or > 100)
        {
            _dialogs.ShowMessage("Settings", "JPEG quality must be between 1 and 100.");
            return false;
        }

        return !YouTubeEnabled || ValidateYouTube();
    }

    private bool ValidateYouTube()
    {
        if (string.IsNullOrWhiteSpace(YouTubeClientId) || string.IsNullOrWhiteSpace(YouTubeClientSecret))
        {
            _dialogs.ShowMessage("Settings", "Google OAuth Client ID and Client Secret are required.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(YouTubeRedirectUri) ||
            !Uri.TryCreate(YouTubeRedirectUri, UriKind.Absolute, out var redirectUri) ||
            !string.Equals(redirectUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            _dialogs.ShowMessage("Settings", "Enter a valid HTTP loopback redirect URI for Google OAuth.");
            return false;
        }

        return true;
    }

    private void LoadFromSettings()
    {
        var settings = _settingsStore.Current;
        MusicFolder = settings.MusicFolder;
        ArtworkSize = settings.ArtworkSize;
        JpegQuality = settings.JpegQuality;
        YouTubeEnabled = settings.YouTubeEnabled;
        YouTubeClientId = settings.YouTubeClientId;
        YouTubeClientSecret = settings.YouTubeClientSecret;
        YouTubeRefreshToken = settings.YouTubeRefreshToken;
        YouTubeRedirectUri = settings.YouTubeRedirectUri;
    }

    private void CopyToSettings()
    {
        var settings = _settingsStore.Current;
        if (!string.Equals(settings.MusicFolder, MusicFolder, StringComparison.OrdinalIgnoreCase))
        {
            settings.CurrentFolder = string.Empty;
        }
        settings.MusicFolder = MusicFolder;
        settings.ArtworkSize = ArtworkSize;
        settings.JpegQuality = JpegQuality;
        settings.YouTubeEnabled = YouTubeEnabled;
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
            CurrentFolder = current.CurrentFolder,
            YouTubeFolder = current.YouTubeFolder,
            ArtworkSize = ArtworkSize,
            JpegQuality = JpegQuality,
            AlbumName = current.AlbumName,
            FilenamePattern = current.FilenamePattern,
            KeepExistingFilename = current.KeepExistingFilename,
            KeepExistingAlbum = current.KeepExistingAlbum,
            AlbumArtistVariousArtists = current.AlbumArtistVariousArtists,
            YouTubeEnabled = YouTubeEnabled,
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
