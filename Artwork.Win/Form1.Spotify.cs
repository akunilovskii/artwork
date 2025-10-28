using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Artwork.Core.Services;
using Artwork.Core.Configuration;
using Artwork.Services;

namespace Artwork.Win;

public partial class Form1
{
    private async Task LoadSpotifyPlaylistsAsync()
    {
        // Skip if already loaded
        if (_spotifyPlaylistsLoaded)
            return;

        try
        {
            var settings = _services.GetRequiredService<AppSettings>();
        
            // Only load if Spotify is enabled and we have credentials
     if (!settings.SpotifyEnabled || 
  string.IsNullOrEmpty(settings.SpotifyClientId) || 
                string.IsNullOrEmpty(settings.SpotifyRefreshToken))
            {
   cmbSpotifyPlaylist.Items.Clear();
                cmbSpotifyPlaylist.Items.Add("Configure Spotify in Settings first");
          cmbSpotifyPlaylist.SelectedIndex = 0;
        cmbSpotifyPlaylist.Enabled = false;
                _spotifyPlaylistsLoaded = true; // Mark as loaded to avoid retry
     return;
     }

         cmbSpotifyPlaylist.Enabled = false;
        cmbSpotifyPlaylist.Items.Clear();
          cmbSpotifyPlaylist.Items.Add("Loading playlists...");
            cmbSpotifyPlaylist.SelectedIndex = 0;

            var spotify = _services.GetRequiredService<ISpotifyService>();
            var playlists = await spotify.GetUserPlaylistsAsync();

   cmbSpotifyPlaylist.Items.Clear();
  
     if (playlists.Count == 0)
            {
  cmbSpotifyPlaylist.Items.Add("No playlists found");
     cmbSpotifyPlaylist.SelectedIndex = 0;
      _spotifyPlaylistsLoaded = true;
           return;
            }

     // Store playlist items with ID and display name
            foreach (var (id, name) in playlists)
            {
   cmbSpotifyPlaylist.Items.Add(new PlaylistItem(id, name));
     }

            // Try to select the previously saved playlist
    var savedPlaylistName = settings.SpotifyPlaylistName;
            if (!string.IsNullOrEmpty(savedPlaylistName))
 {
       for (int i = 0; i < cmbSpotifyPlaylist.Items.Count; i++)
      {
         if (cmbSpotifyPlaylist.Items[i] is PlaylistItem item && 
        item.Name.Equals(savedPlaylistName, StringComparison.OrdinalIgnoreCase))
    {
       cmbSpotifyPlaylist.SelectedIndex = i;
  break;
    }
   }
    }

          // If no match found or no saved playlist, select first item
            if (cmbSpotifyPlaylist.SelectedIndex == -1 && cmbSpotifyPlaylist.Items.Count > 0)
      {
      cmbSpotifyPlaylist.SelectedIndex = 0;
            }

        cmbSpotifyPlaylist.Enabled = true;
       _spotifyPlaylistsLoaded = true;
    }
        catch (Exception ex)
  {
            cmbSpotifyPlaylist.Items.Clear();
          cmbSpotifyPlaylist.Items.Add($"Error: {ex.Message}");
      cmbSpotifyPlaylist.SelectedIndex = 0;
       cmbSpotifyPlaylist.Enabled = false;
       _spotifyPlaylistsLoaded = true; // Mark as loaded to avoid retry
        }
    }

    /// <summary>
    /// Force reload Spotify playlists (e.g., after auth or settings change)
    /// </summary>
    private async Task RefreshSpotifyPlaylistsAsync()
    {
        _spotifyPlaylistsLoaded = false;
        await LoadSpotifyPlaylistsAsync();
    }

    private void ChkSelectAll_CheckedChanged(object? sender, EventArgs e)
    {
        if (gridSpotify == null) return;

        var selectColumn = gridSpotify.Columns["Select"];
        if (selectColumn == null) return;

        foreach (DataGridViewRow row in gridSpotify.Rows)
        {
    if (!row.IsNewRow)
           row.Cells[selectColumn.Index].Value = chkSelectAll.Checked;
        }
    }

 private async void BtnSpotifyDiscover_Click(object? sender, EventArgs e)
 {
 if (!ValidateSettings(out var err))
 {
 MessageBox.Show(this, err, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
 return;
 }
 await DiscoverSpotifyCandidatesAsync();
 }

 private async void BtnSpotifyAddSelected_Click(object? sender, EventArgs e)
 {
 await AddSelectedToPlaylistAsync();
 }

 private void BtnSpotifyStart_Click(object? sender, EventArgs e)
 {
 _ = DiscoverSpotifyCandidatesAsync();
 }

 private async Task DiscoverSpotifyCandidatesAsync()
 {
 btnSpotifyDiscover.Enabled = false;
 progressSpotify.IsMarquee = true;
 lblSpotifyInfo.Text = "Discovering local tracks and matching on Spotify...";
 gridSpotify.Rows.Clear();

 try
 {
 var metadata = _services.GetRequiredService<ITrackMetadataService>();
 var spotify = _services.GetRequiredService<ISpotifyService>();

 var mp3Files = Directory.GetFiles(txtMusicFolder.Text, "*.mp3", SearchOption.AllDirectories);
 var localTracks = new List<(string file, string artist, string title)>();
 int i =0;
 foreach (var f in mp3Files)
 {
 try
 {
 var ti = await metadata.ExtractTrackInfoAsync(f);
 if (ti.HasValidMetadata)
 localTracks.Add((f, ti.Artist, ti.Title));
 }
 catch { }

 i++;
 if (i %200 ==0)
 lblSpotifyInfo.Text = $"Scanned {i}/{mp3Files.Length} files...";
 }

 var existingUris = await spotify.GetPlaylistTrackUrisAsync();

 int resolved =0;
 foreach (var (artist, title, file) in localTracks)
 {
 var match = await spotify.FindTrackAsync(artist, title);
 if (match?.uri != null && !existingUris.Contains(match.Value.uri))
 {
 if (gridSpotify.Columns.Count ==0)
 {
 // Setup columns on first use
 var selectCol = new DataGridViewCheckBoxColumn { Name = "Select", HeaderText = "Select", Width =60 };
 gridSpotify.Columns.Add(selectCol);
 gridSpotify.Columns.Add("File", "File");
 gridSpotify.Columns.Add("LocalArtist", "Local Artist");
 gridSpotify.Columns.Add("LocalTitle", "Local Title");
 gridSpotify.Columns.Add("RemoteArtist", "Remote Artist");
 gridSpotify.Columns.Add("RemoteTitle", "Remote Title");
 gridSpotify.Columns.Add("RemoteUri", "Remote Uri");
 }
 gridSpotify.Rows.Add(true, Path.GetFileName(file), artist, title, match.Value.artist, match.Value.name, match.Value.uri);
 }
 resolved++;
 if (resolved %50 ==0)
 lblSpotifyInfo.Text = $"Resolved {resolved}/{localTracks.Count}...";
 }

 lblSpotifyInfo.Text = $"Candidates not in playlist: {gridSpotify.Rows.Count}. Select rows and click 'Add selected'.";
 }
 catch (Exception ex)
 {
 MessageBox.Show(this, $"Spotify error: {ex.Message}", "Spotify", MessageBoxButtons.OK, MessageBoxIcon.Error);
 }
 finally
 {
 progressSpotify.IsMarquee = false;
 btnSpotifyDiscover.Enabled = true;
 }
 }

 private async Task AddSelectedToPlaylistAsync()
 {
 var spotify = _services.GetRequiredService<ISpotifyService>();
 var selectedUris = new List<string>();
 foreach (DataGridViewRow row in gridSpotify.Rows)
 {
 if (row.Cells["Select"].Value is bool sel && sel)
 {
 var uri = row.Cells["RemoteUri"].Value?.ToString();
 if (!string.IsNullOrEmpty(uri))
 selectedUris.Add(uri);
 }
 }

 if (selectedUris.Count ==0)
 {
 MessageBox.Show(this, "No rows selected.", "Spotify", MessageBoxButtons.OK, MessageBoxIcon.Information);
 return;
 }

 lblSpotifyInfo.Text = "Adding tracks to playlist...";
 progressSpotify.IsMarquee = true;

 try
 {
 await spotify.AddUrisToPlaylistAsync(selectedUris, (done, total) =>
 {
 BeginInvoke(() => lblSpotifyInfo.Text = $"Added {done}/{total}...");
 });
 MessageBox.Show(this, "Spotify playlist updated.", "Spotify", MessageBoxButtons.OK, MessageBoxIcon.Information);
 }
 catch (Exception ex)
 {
 MessageBox.Show(this, $"Failed to add tracks: {ex.Message}", "Spotify", MessageBoxButtons.OK, MessageBoxIcon.Error);
 }
 finally
 {
 progressSpotify.IsMarquee = false;
 }
 }

 private async void BtnTestSpotify_Click(object? sender, EventArgs e)
 {
 try
 {
 var http = _services.GetRequiredService<HttpClient>();
 var baseSettings = _services.GetRequiredService<AppSettings>();

 if (!chkEnableSpotify.Checked)
 {
 MessageBox.Show(this, "Enable Spotify first.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
 return;
 }

 // Use a temporary settings instance with the redirect URI from the UI
 var tempSettings = new AppSettings
 {
 SpotifyClientId = txtSpotifyClientId.Text,
 SpotifyClientSecret = txtSpotifyClientSecret.Text,
 SpotifyRedirectUri = txtSpotifyRedirectUri.Text,
 SpotifyScopes = baseSettings.SpotifyScopes
 };
 var auth = new SpotifyAuthService(http, tempSettings);
 var token = await auth.AcquireRefreshTokenAsync();
 txtSpotifyRefreshToken.Text = token;

 // Persist the new refresh token to settings
 var updated = BuildSettingsFromUi();
 updated.SpotifyRefreshToken = token;
 PersistSettings(updated);

 // Refresh playlists теперь, когда у нас есть действительная аутентификация
 await RefreshSpotifyPlaylistsAsync();

 // Bring app back to foreground and notify
 BringAppToFront();
 ToastForm.ShowToast(this, "Successfully acquired refresh token. New token was saved to app settings.", "Settings", 3000);
 }
 catch (Exception ex)
 {
 // Try to bring the app to foreground even on failure so users see the message
 BringAppToFront();
 MessageBox.Show(this, $"Spotify auth failed: {ex.Message}", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Error);
 }
 }
}
