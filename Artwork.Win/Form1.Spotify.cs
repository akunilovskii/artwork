using System.Linq;
using Artwork.Core.Configuration;
using Artwork.Core.Services;
using Artwork.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Artwork.Win;

public partial class Form1
{
    // Suppress grid event handlers when making programmatic changes
    private bool _suppressSpotifyGridEvents = false;
    // Checkbox placed in the Select column header to allow select/deselect all
    private CheckBox? _gridHeaderCheckBox;

    // For custom selection behavior (click toggles like Ctrl)
    private int _lastClickedRowIndex = -1;
    private bool _applyPendingSelection = false;
    private HashSet<int> _pendingSelectedRows = new();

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
                cmbSpotifyPlaylist.SelectedIndex =0;
                cmbSpotifyPlaylist.Enabled = false;
                _spotifyPlaylistsLoaded = true; // Mark as loaded to avoid retry
                return;
            }

            cmbSpotifyPlaylist.Enabled = false;
            cmbSpotifyPlaylist.Items.Clear();
            cmbSpotifyPlaylist.Items.Add("Loading playlists...");
            cmbSpotifyPlaylist.SelectedIndex =0;

            var spotify = _services.GetRequiredService<ISpotifyService>();
            var playlists = await spotify.GetUserPlaylistsAsync();

            cmbSpotifyPlaylist.Items.Clear();

            if (playlists.Count ==0)
            {
                cmbSpotifyPlaylist.Items.Add("No playlists found");
                cmbSpotifyPlaylist.SelectedIndex =0;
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
                for (int i =0; i < cmbSpotifyPlaylist.Items.Count; i++)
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
            if (cmbSpotifyPlaylist.SelectedIndex == -1 && cmbSpotifyPlaylist.Items.Count >0)
            {
                cmbSpotifyPlaylist.SelectedIndex =0;
            }

            cmbSpotifyPlaylist.Enabled = true;
            _spotifyPlaylistsLoaded = true;
        }
        catch (Exception ex)
        {
            cmbSpotifyPlaylist.Items.Clear();
            cmbSpotifyPlaylist.Items.Add($"Error: {ex.Message}");
            cmbSpotifyPlaylist.SelectedIndex =0;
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
            if (row.IsNewRow) continue;

            // Skip 'Not found' rows and any rows where Select isn't a checkbox cell
            var status = row.Cells["Status"]?.Value?.ToString();
            if (string.Equals(status, "Not found", StringComparison.OrdinalIgnoreCase)) continue;

            var cell = row.Cells[selectColumn.Index];
            if (cell is DataGridViewCheckBoxCell)
                cell.Value = chkSelectAll.Checked;
        }
    }

    private async void BtnSpotifyDiscover_Click(object? sender, EventArgs e)
    {
        if (!ValidateSpotifySettings(out var err))
        {
            MessageBox.Show(this, err, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        await DiscoverSpotifyCandidatesAsync();
    }
    
    private bool ValidateSpotifySettings(out string error)
    {
        error = string.Empty;
        // Check Spotify folder instead of Scan screen music folder
        var spotifyFolder = txtSpotifyFolder?.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(spotifyFolder) || !Directory.Exists(spotifyFolder))
        {
            error = "Spotify music folder is invalid or does not exist.";
            return false;
        }
        // Only validate Spotify-specific settings
        if (chkEnableSpotify.Checked)
        {
            if (string.IsNullOrWhiteSpace(txtSpotifyClientId.Text) || string.IsNullOrWhiteSpace(txtSpotifyClientSecret.Text))
            {
                error = "Spotify Client ID/Secret are required when Spotify is enabled.";
                return false;
            }
            if (cmbSpotifyPlaylist.SelectedItem == null || cmbSpotifyPlaylist.SelectedIndex < 0)
            {
                error = "Please select a Spotify playlist.";
                return false;
            }
        }
        return true;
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

        // Yield to the UI thread so the above state changes are rendered before heavy work begins
        await Task.Yield();

        try
        {
            var metadata = _services.GetRequiredService<ITrackMetadataService>();
            var spotify = _services.GetRequiredService<ISpotifyService>();

            // Fetch playlist URIs and track metadata FIRST so we can avoid searching for tracks already present
            var existingUris = await spotify.GetPlaylistTrackUrisAsync();
            var playlistTracks = await spotify.GetPlaylistTracksAsync();
            
            // Build set of tracks already in playlist using normalized artist+title comparison
            var playlistTrackKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            static string NormalizeKey(string? artist, string? title)
            {
                string s = (artist ?? string.Empty) + "|" + (title ?? string.Empty);
                var cleaned = new string(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
                return cleaned;
            }
            foreach (var (uri, name, artistName) in playlistTracks)
            {
                playlistTrackKeys.Add(NormalizeKey(artistName, name));
            }

            // Build local tracks list.
            // If the Scan grid already contains results, reuse those instead of rescanning the directory.
            var localTracks = new List<(string file, string artist, string title)>();
            if (gridScanLog != null && gridScanLog.Rows.Count > 0)
            {
                foreach (DataGridViewRow row in gridScanLog.Rows)
                {
                    if (row.IsNewRow) continue;
                    var fileName = row.Cells["Filename"]?.Value?.ToString() ?? string.Empty;
                    var artist = row.Cells["Artist"]?.Value?.ToString() ?? string.Empty;
                    var title = row.Cells["Title"]?.Value?.ToString() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(artist) && !string.IsNullOrWhiteSpace(title))
                        localTracks.Add((fileName, artist, title));
                }
            }
            else
            {
                // Offload file system enumeration to the thread-pool to avoid blocking the UI thread
                // Use Spotify folder instead of Scan screen music folder
                var spotifyFolder = txtSpotifyFolder?.Text ?? string.Empty;
                if (string.IsNullOrWhiteSpace(spotifyFolder) || !Directory.Exists(spotifyFolder))
                {
                    lblSpotifyInfo.Text = "Please select a music folder in the Spotify screen.";
                    return;
                }
                var mp3Files = await Task.Run(() => Directory.GetFiles(spotifyFolder, "*.mp3", SearchOption.AllDirectories));
                int i = 0;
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
                    if (i % 200 == 0)
                        lblSpotifyInfo.Text = $"Scanned {i}/{mp3Files.Length} files...";
                }
            }

            // Filter: Only search Spotify for local tracks that are NOT already in the playlist (by normalized artist+title)
            var toSearch = localTracks.Where(t =>
                !string.IsNullOrWhiteSpace(t.artist) && !string.IsNullOrWhiteSpace(t.title) &&
                !playlistTrackKeys.Contains(NormalizeKey(t.artist, t.title)))
                .ToList();

            // Show how many are already in playlist vs need searching
            var alreadyInPlaylist = localTracks.Count - toSearch.Count;
            if (alreadyInPlaylist > 0)
            {
                lblSpotifyInfo.Text = $"Found {alreadyInPlaylist} tracks already in playlist. Searching {toSearch.Count} candidates...";
            }

            int resolved = 0;
            foreach (var (file, artist, title) in toSearch)
            {
                var match = await spotify.FindTrackAsync(artist, title);
                if (match?.uri != null)
                {
                    // Check if this URI is already in the playlist
                    if (existingUris.Contains(match.Value.uri))
                    {
                        // Track is already in playlist by URI - skip it (already filtered by normalized key, but double-check)
                        resolved++;
                        if (resolved % 50 == 0)
                            lblSpotifyInfo.Text = $"Resolved {resolved}/{toSearch.Count}...";
                        continue;
                    }

                    // Relaxed matching: accept if artists have token overlap
                    static string NormalizeAlphaNum(string? s)
                    {
                        return new string((s ?? string.Empty).ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
                    }

                    var cleanRemoteArtist = NormalizeAlphaNum(match.Value.artist);
                    var cleanLocalArtist = NormalizeAlphaNum(artist);
                    var cleanRemoteTitle = NormalizeAlphaNum(match.Value.name);
                    var cleanLocalTitle = NormalizeAlphaNum(title);

                    bool titleMatches = !string.IsNullOrEmpty(cleanLocalTitle) && cleanLocalTitle == cleanRemoteTitle;

                    bool artistTokenOverlap = false;
                    if (!string.IsNullOrEmpty(cleanLocalArtist) && !string.IsNullOrEmpty(cleanRemoteArtist))
                    {
                        // split original artist strings on non-letter/digit to preserve tokens
                        var localTokens = (artist ?? string.Empty).ToLowerInvariant().Split(new char[] { ',', '&', ';', '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(t => new string(t.Where(char.IsLetterOrDigit).ToArray())).Where(t => t.Length > 0).ToList();
                        var remoteTokens = (match.Value.artist ?? string.Empty).ToLowerInvariant().Split(new char[] { ',', '&', ';', '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(t => new string(t.Where(char.IsLetterOrDigit).ToArray())).Where(t => t.Length > 0).ToList();

                        foreach (var lt in localTokens)
                        {
                            if (remoteTokens.Any(rt => rt.Contains(lt) || lt.Contains(rt)))
                            {
                                artistTokenOverlap = true;
                                break;
                            }
                        }

                        // Cross-script fallback: local file may use a different script than
                        // Spotify's canonical name (e.g. "Альянс" vs "Alyans", or the reverse).
                        // Token comparison cannot bridge scripts, so when the title already
                        // matched and one side is Cyrillic while the other is Latin, accept it.
                        if (!artistTokenOverlap && titleMatches)
                        {
                            bool localHasCyrillic = (artist ?? string.Empty).Any(c => c > '\u024F' && char.IsLetter(c));
                            bool remoteHasCyrillic = (match.Value.artist ?? string.Empty).Any(c => c > '\u024F' && char.IsLetter(c));
                            artistTokenOverlap = localHasCyrillic != remoteHasCyrillic;
                        }
                    }

                    // Accept as candidate only if artist token overlaps with remote match
                    if (artistTokenOverlap)
                    {
                        // Add a selectable candidate. Use filename if available, otherwise show last path segment
                        var displayFile = string.IsNullOrEmpty(file) ? Path.GetFileName(match.Value.name) : Path.GetFileName(file);
                        gridSpotify.Rows.Add(true, displayFile, artist, title, match.Value.artist, match.Value.name, "", match.Value.uri);
                    }
                    else
                    {
                        // Treat as Not found (non-selectable)
                        var displayFile = string.IsNullOrEmpty(file) ? Path.GetFileName(match.Value.name) : Path.GetFileName(file);
                        gridSpotify.Rows.Add(false, displayFile, artist, title, "", "", "Not found", "");
                        var nfRow = gridSpotify.Rows[gridSpotify.Rows.Count - 1];
                        nfRow.DefaultCellStyle.ForeColor = Color.FromArgb(200, 50, 50);

                        var selectCol = gridSpotify.Columns["Select"];
                        if (selectCol != null)
                        {
                            var colIndex = selectCol.Index;
                            nfRow.Cells[colIndex] = new DataGridViewTextBoxCell { Value = string.Empty };
                            nfRow.Cells[colIndex].ReadOnly = true;
                        }

                        nfRow.ReadOnly = true;
                        nfRow.DefaultCellStyle.SelectionBackColor = nfRow.DefaultCellStyle.BackColor;
                        nfRow.DefaultCellStyle.SelectionForeColor = nfRow.DefaultCellStyle.ForeColor;
                    }
                }
                else
                {
                    // No match found on Spotify - add as Not found (non-selectable)
                    var displayFile = string.IsNullOrEmpty(file) ? Path.GetFileName(title) : Path.GetFileName(file);
                    gridSpotify.Rows.Add(false, displayFile, artist, title, "", "", "Not found", "");
                    var nfRow = gridSpotify.Rows[gridSpotify.Rows.Count - 1];
                    nfRow.DefaultCellStyle.ForeColor = Color.FromArgb(200, 50, 50);

                    var selectColumn = gridSpotify.Columns["Select"];
                    if (selectColumn != null)
                    {
                        var colIndex = selectColumn.Index;
                        nfRow.Cells[colIndex] = new DataGridViewTextBoxCell { Value = string.Empty };
                        nfRow.Cells[colIndex].ReadOnly = true;
                    }

                    nfRow.ReadOnly = true;
                    nfRow.DefaultCellStyle.SelectionBackColor = nfRow.DefaultCellStyle.BackColor;
                    nfRow.DefaultCellStyle.SelectionForeColor = nfRow.DefaultCellStyle.ForeColor;
                }

                resolved++;
                if (resolved % 50 == 0)
                    lblSpotifyInfo.Text = $"Resolved {resolved}/{toSearch.Count}...";
            }

            lblSpotifyInfo.Text = $"Candidates not in playlist: {gridSpotify.Rows.Count}. Select rows and click 'Add selected'.";
        }
        catch (Exception ex)
        {
            // Use disappearing toast instead of blocking MessageBox
            ToastForm.ShowToast(this, $"Spotify error: {ex.Message}", "Spotify", 4000);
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
            ToastForm.ShowToast(this, "No rows selected.", "Spotify",2000);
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

            // Remove rows that were added from the grid so the list reflects remaining candidates
            for (int i = gridSpotify.Rows.Count -1; i >=0; i--)
            {
                var row = gridSpotify.Rows[i];
                if (row.IsNewRow) continue;
                var uri = row.Cells["RemoteUri"].Value?.ToString();
                if (!string.IsNullOrEmpty(uri) && selectedUris.Contains(uri))
                {
                    gridSpotify.Rows.RemoveAt(i);
                }
            }
            // Update UI and notify
            UpdateSpotifyHeaderCheckState();
            lblSpotifyInfo.Text = $"Candidates not in playlist: {gridSpotify.Rows.Count}. Select rows and click 'Add selected'.";
            ToastForm.ShowToast(this, "Spotify playlist updated.", "Spotify",3000);
        }
        catch (Exception ex)
        {
            ToastForm.ShowToast(this, $"Failed to add tracks: {ex.Message}", "Spotify",4000);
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

            // Refresh playlists ������, ����� � ��� ���� �������������� ��������������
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

    private void GridSpotify_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
    {
        if (_suppressSpotifyGridEvents) return;
        if (gridSpotify.CurrentCell is DataGridViewCheckBoxCell)
        {
            // Commit immediately so CellValueChanged fires
            gridSpotify.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }
    }

    private void GridSpotify_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (_suppressSpotifyGridEvents) return;
        if (e.RowIndex <0 || e.ColumnIndex <0) return;

        var col = gridSpotify.Columns[e.ColumnIndex];
        if (col.Name == "Select")
        {
            try
            {
                _suppressSpotifyGridEvents = true;
                // Do not change row.Selected here � keep checkbox independent from row selection
                // This allows multiple checkboxes to be toggled without affecting selection
            }
            finally
            {
                _suppressSpotifyGridEvents = false;
            }
            UpdateSpotifyHeaderCheckState();
        }
    }

    private void GridSpotify_CellMouseDown(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e == null || e.RowIndex <0) return;
        if (e.Button != MouseButtons.Left) return;

        // If clicked the checkbox cell, don't change selection here � let the checkbox handle its own toggle
        if (e.ColumnIndex >=0)
        {
            var clickedCol = gridSpotify.Columns[e.ColumnIndex];
            if (clickedCol != null && clickedCol.Name == "Select")
                return;
        }

        bool shift = (ModifierKeys & Keys.Shift) == Keys.Shift;

        if (shift && _lastClickedRowIndex >=0)
        {
            // Select a contiguous range between last clicked and current
            int start = Math.Min(_lastClickedRowIndex, e.RowIndex);
            int end = Math.Max(_lastClickedRowIndex, e.RowIndex);
            _pendingSelectedRows.Clear();
            for (int i = start; i <= end; i++)
                _pendingSelectedRows.Add(i);
        }
        else
        {
            // Toggle the clicked row selection without clearing others
            _pendingSelectedRows.Clear();
            foreach (DataGridViewRow r in gridSpotify.SelectedRows)
                _pendingSelectedRows.Add(r.Index);

            if (_pendingSelectedRows.Contains(e.RowIndex))
                _pendingSelectedRows.Remove(e.RowIndex);
            else
                _pendingSelectedRows.Add(e.RowIndex);
        }

        _applyPendingSelection = true;
        _lastClickedRowIndex = e.RowIndex;
    }

    private void GridSpotify_SelectionChanged(object? sender, EventArgs e)
    {
        // Prevent handling when programmatic changes are in progress
        if (_suppressSpotifyGridEvents) return;

        if (_applyPendingSelection)
        {
            try
            {
                _suppressSpotifyGridEvents = true;
                gridSpotify.ClearSelection();
                foreach (var idx in _pendingSelectedRows)
                {
                    if (idx >= 0 && idx < gridSpotify.Rows.Count)
                        gridSpotify.Rows[idx].Selected = true;
                }
            }
            finally
            {
                _suppressSpotifyGridEvents = false;
                _applyPendingSelection = false;
            }
            UpdateSpotifyHeaderCheckState();
            return;
        }

        // No longer syncing selection to checkboxes; leave checkbox state independent
        UpdateSpotifyHeaderCheckState();
    }

    private void UpdateSpotifyHeaderCheckState()
    {
        if (_gridHeaderCheckBox == null) return;
        bool anyRows = false;
        bool allChecked = true;
        foreach (DataGridViewRow row in gridSpotify.Rows)
        {
            if (row.IsNewRow) continue;
            // Ignore 'Not found' rows when calculating header state
            var status = row.Cells["Status"]?.Value?.ToString();
            if (string.Equals(status, "Not found", StringComparison.OrdinalIgnoreCase)) continue;
            anyRows = true;
            if (!(row.Cells["Select"].Value is bool b && b))
            {
                allChecked = false;
                break;
            }
        }

        // Avoid recursion when setting state programmatically
        _gridHeaderCheckBox.CheckedChanged -= GridHeaderCheckBox_CheckedChanged;
        _gridHeaderCheckBox.Checked = anyRows && allChecked;
        _gridHeaderCheckBox.CheckedChanged += GridHeaderCheckBox_CheckedChanged;
    }

    private void EnsureHeaderCheckBox()
    {
        if (_gridHeaderCheckBox != null) return;
        _gridHeaderCheckBox = new CheckBox
        {
            Size = new Size(28,28),
            BackColor = Color.Transparent,
            ThreeState = false
        };
        _gridHeaderCheckBox.CheckedChanged += GridHeaderCheckBox_CheckedChanged;
        gridSpotify.Controls.Add(_gridHeaderCheckBox);
        // Position now
        PositionSpotifyHeaderCheckBox();

        // Reposition on grid changes
        gridSpotify.Scroll += (s, e) => PositionSpotifyHeaderCheckBox();
        gridSpotify.ColumnWidthChanged += (s, e) => PositionSpotifyHeaderCheckBox();
        gridSpotify.SizeChanged += (s, e) => PositionSpotifyHeaderCheckBox();

        // Attach mouse down handler for custom selection behavior
        gridSpotify.CellMouseDown += GridSpotify_CellMouseDown;
    }

    private void PositionSpotifyHeaderCheckBox()
    {
        if (_gridHeaderCheckBox == null) return;
        var col = gridSpotify.Columns["Select"];
        if (col == null) return;
        var rect = gridSpotify.GetCellDisplayRectangle(col.Index, -1, true);

        // Measure the header text width and position checkbox4px to the right of the last character
        var headerText = col.HeaderText ?? "";
        var headerFont = gridSpotify.ColumnHeadersDefaultCellStyle.Font ?? gridSpotify.Font;
        var padding = gridSpotify.ColumnHeadersDefaultCellStyle.Padding;
        var textSize = TextRenderer.MeasureText(headerText, headerFont);
        // x = left of header cell + left padding + text width +4px
        var x = rect.X + padding.Left + textSize.Width +4;
        var y = rect.Y + (rect.Height - _gridHeaderCheckBox.Height) /2;
        _gridHeaderCheckBox.Location = new Point(Math.Max(0, x), Math.Max(0, y));
        _gridHeaderCheckBox.BringToFront();
    }

    private void GridHeaderCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (_suppressSpotifyGridEvents) return;
        if (_gridHeaderCheckBox == null) return;

        try
        {
            _suppressSpotifyGridEvents = true;
            bool check = _gridHeaderCheckBox.Checked;

            // Ensure any active edit is committed so checkbox values can be set reliably
            try { gridSpotify.EndEdit(); } catch { }

            foreach (DataGridViewRow row in gridSpotify.Rows)
            {
                if (row.IsNewRow) continue;
                var status = row.Cells["Status"]?.Value?.ToString();
                // Skip Not found rows
                if (string.Equals(status, "Not found", StringComparison.OrdinalIgnoreCase)) continue;

                var cell = row.Cells["Select"];
                if (cell is DataGridViewCheckBoxCell)
                    cell.Value = check;
            }

            // Force redraw to ensure UI shows updated checkbox states
            gridSpotify.Refresh();
            UpdateSpotifyHeaderCheckState();
        }
        finally
        {
            _suppressSpotifyGridEvents = false;
        }
    }
}
