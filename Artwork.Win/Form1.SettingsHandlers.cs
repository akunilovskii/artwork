using Artwork.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Artwork.Win;

public partial class Form1
{
    private bool _isBindingSettings;

    private void BindSettingsToUi()
    {
        var settings = _services.GetRequiredService<AppSettings>();
        _isBindingSettings = true;

        // Bind general settings - update both music folder textboxes (scan screen and settings screen)
        txtMusicFolder.Text = settings.MusicFolder ?? string.Empty;
        if (txtSettingsMusicFolder != null)
        {
            txtSettingsMusicFolder.Text = settings.MusicFolder ?? string.Empty;
        }
        
        // Bind Spotify folder
        if (txtSpotifyFolder != null)
        {
            txtSpotifyFolder.Text = settings.SpotifyFolder ?? string.Empty;
        }
        numArtworkSize.Value = settings.ArtworkSize;
        numJpegQuality.Value = settings.JpegQuality;

        // Bind scan screen settings
        txtScanPattern.Text = settings.FilenamePattern ?? "%artist% - %title%";
        txtScanAlbum.Text = settings.AlbumName ?? string.Empty;
        chkKeepExistingFilename.Checked = settings.KeepExistingFilename;
        chkKeepExistingAlbum.Checked = settings.KeepExistingAlbum;
        chkAlbumArtistVariousArtists.Checked = settings.AlbumArtistVariousArtists;

        // Bind Spotify settings
        chkEnableSpotify.Checked = settings.SpotifyEnabled;
        txtSpotifyClientId.Text = settings.SpotifyClientId ?? string.Empty;
        txtSpotifyClientSecret.Text = settings.SpotifyClientSecret ?? string.Empty;
        txtSpotifyRefreshToken.Text = settings.SpotifyRefreshToken ?? string.Empty;
        txtSpotifyPlaylistId.Text = settings.SpotifyPlaylistId ?? string.Empty;
        txtSpotifyRedirectUri.Text = settings.SpotifyRedirectUri ?? string.Empty;

        UpdateScanFolderDisplay();

        // Synchronize Spotify controls state
        ChkEnableSpotify_CheckedChanged(chkEnableSpotify, EventArgs.Empty);

        // Load Spotify playlists (async, will populate dropdown)
        _ = LoadSpotifyPlaylistsAsync();
        _isBindingSettings = false;
    }

    private void UpdateScanFolderDisplay()
    {
        var s = _services.GetRequiredService<AppSettings>();
        txtMusicFolder.Text = s.MusicFolder ?? string.Empty;
        if (txtSettingsMusicFolder != null)
        {
            txtSettingsMusicFolder.Text = s.MusicFolder ?? string.Empty;
        }
        ValidateDirectoryAndUpdateUI();
    }

    private void ValidateDirectoryAndUpdateUI()
    {
        var s = _services.GetRequiredService<AppSettings>();
        _directoryValid = !string.IsNullOrWhiteSpace(s.MusicFolder) && Directory.Exists(s.MusicFolder);

        // Enable/disable scan buttons based on directory validity
        if (btnScanStart != null)
        {
            btnScanStart.Enabled = _directoryValid;
            // Apply visual state to ensure correct appearance
            ApplyVisualState(btnScanStart);
        }
        if (btnScanReportOnly != null)
        {
            btnScanReportOnly.Enabled = _directoryValid;
            // Apply visual state to ensure correct appearance
            ApplyVisualState(btnScanReportOnly);
        }
    }

    private void TxtScanPattern_TextChanged(object? sender, EventArgs e)
    {
        if (_isBindingSettings) return;
        // Restart the debounce timer
        _patternDebounceTimer.Stop();
        _patternDebounceTimer.Start();
    }

    private void TxtScanAlbum_TextChanged(object? sender, EventArgs e)
    {
        if (_isBindingSettings) return;
        // Restart the debounce timer
        _albumDebounceTimer.Stop();
        _albumDebounceTimer.Start();
    }

    private void BtnOpenScanFolder_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select Music Folder",
        };

        if (Directory.Exists(txtMusicFolder.Text))
        {
            dialog.SelectedPath = txtMusicFolder.Text;
        }
        else if (txtSettingsMusicFolder != null && Directory.Exists(txtSettingsMusicFolder.Text))
        {
            dialog.SelectedPath = txtSettingsMusicFolder.Text;
        }

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                // Build from current UI, then override MusicFolder with selection
                var newSettings = BuildSettingsFromUi();
                newSettings.MusicFolder = dialog.SelectedPath;

                PersistSettings(newSettings);

                // Update both textboxes
                txtMusicFolder.Text = dialog.SelectedPath;
                if (txtSettingsMusicFolder != null)
                {
                    txtSettingsMusicFolder.Text = dialog.SelectedPath;
                }
                ValidateDirectoryAndUpdateUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Failed to update folder: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void BtnOpenSpotifyFolder_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select Music Folder",
        };

        if (txtSpotifyFolder != null && Directory.Exists(txtSpotifyFolder.Text))
        {
            dialog.SelectedPath = txtSpotifyFolder.Text;
        }

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                // Build from current UI, then override SpotifyFolder with selection
                var newSettings = BuildSettingsFromUi();
                newSettings.SpotifyFolder = dialog.SelectedPath;

                PersistSettings(newSettings);

                // Update textbox
                if (txtSpotifyFolder != null)
                {
                    txtSpotifyFolder.Text = dialog.SelectedPath;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Failed to update folder: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void BtnSaveSettings_Click(object? sender, EventArgs e)
    {
        try
        {
            var newSettings = BuildSettingsFromUi();
            PersistSettings(newSettings);

            BindSettingsToUi();

            ToastForm.ShowToast(this, "Settings saved.", "Settings");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Failed to save settings: {ex.Message}", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ChkEnableSpotify_CheckedChanged(object? sender, EventArgs e)
    {
        var isEnabled = chkEnableSpotify.Checked;

        // Enable/disable Spotify-related controls based on checkbox state
        txtSpotifyClientId.Enabled = isEnabled;
        txtSpotifyClientSecret.Enabled = isEnabled;
        txtSpotifyRefreshToken.Enabled = isEnabled;
        txtSpotifyPlaylistId.Enabled = isEnabled;
        txtSpotifyRedirectUri.Enabled = isEnabled;
        btnTestSpotify.Enabled = isEnabled;
    }

    private void CmbSpotifyPlaylist_SelectedIndexChanged(object? sender, EventArgs e)
    {
        try
        {
            // Only save if the selected item is a valid PlaylistItem
            if (cmbSpotifyPlaylist.SelectedItem is PlaylistItem selectedItem)
            {
                var newSettings = BuildSettingsFromUi();
                // Save both the name and ID
                newSettings.SpotifyPlaylistName = selectedItem.Name;
                newSettings.SpotifyPlaylistId = selectedItem.Id;
                PersistSettings(newSettings);
            }
        }
        catch (Exception)
        {
            // Silent fail for auto-save
        }
    }
}
