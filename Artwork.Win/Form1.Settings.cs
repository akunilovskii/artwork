using Artwork.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace Artwork.Win;

public partial class Form1
{
    // Builds AppSettings from current UI control values
    private AppSettings BuildSettingsFromUi()
    {
        var currentSettings = _services.GetRequiredService<AppSettings>();

        // Get selected playlist info
        string playlistName = string.Empty;
        string playlistId = currentSettings.SpotifyPlaylistId; // Keep existing ID as default

        if (cmbSpotifyPlaylist.SelectedItem is PlaylistItem playlistItem)
        {
            playlistName = playlistItem.Name;
            playlistId = playlistItem.Id;
        }
        else if (cmbSpotifyPlaylist.SelectedItem != null)
        {
            playlistName = cmbSpotifyPlaylist.SelectedItem.ToString() ?? string.Empty;
        }

        // Get music folder from whichever textbox is available (settings screen or scan screen)
        string musicFolder = txtSettingsMusicFolder?.Text ?? txtMusicFolder.Text;

        return new AppSettings
        {
            MusicFolder = musicFolder,
            ArtworkSize = (int)numArtworkSize.Value,
            JpegQuality = (int)numJpegQuality.Value,
            SpotifyPlaylistName = playlistName,
            AlbumName = txtScanAlbum.Text,
            FilenamePattern = txtScanPattern.Text,
            SpotifyEnabled = chkEnableSpotify.Checked,
            SpotifyClientId = txtSpotifyClientId.Text,
            SpotifyClientSecret = txtSpotifyClientSecret.Text,
            SpotifyRefreshToken = txtSpotifyRefreshToken.Text,
            SpotifyPlaylistId = playlistId,
            SpotifyRedirectUri = txtSpotifyRedirectUri.Text,
            SpotifyScopes = currentSettings.SpotifyScopes
        };
    }

    // Persists settings to disk and updates the singleton instance
    private void PersistSettings(AppSettings newSettings)
    {
        // Write to disk
        var json = JsonSerializer.Serialize(newSettings, _writeOptions);
        var path = Program.GetSettingsPath();
        System.IO.File.WriteAllText(path, json);

        // Update singleton instance
        var currentSettings = _services.GetRequiredService<AppSettings>();
        currentSettings.MusicFolder = newSettings.MusicFolder;
        currentSettings.ArtworkSize = newSettings.ArtworkSize;
        currentSettings.JpegQuality = newSettings.JpegQuality;
        currentSettings.SpotifyPlaylistName = newSettings.SpotifyPlaylistName;
        currentSettings.AlbumName = newSettings.AlbumName;
        currentSettings.FilenamePattern = newSettings.FilenamePattern;
        currentSettings.SpotifyEnabled = newSettings.SpotifyEnabled;
        currentSettings.SpotifyClientId = newSettings.SpotifyClientId;
        currentSettings.SpotifyClientSecret = newSettings.SpotifyClientSecret;
        currentSettings.SpotifyRefreshToken = newSettings.SpotifyRefreshToken;
        currentSettings.SpotifyPlaylistId = newSettings.SpotifyPlaylistId;
        currentSettings.SpotifyRedirectUri = newSettings.SpotifyRedirectUri;
        // Intentionally not changing SpotifyScopes here
    }
}
