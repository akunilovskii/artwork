using Artwork.Core.Configuration;
using Artwork.Core.Services;
using Artwork.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Artwork.Win;

public partial class Form1
{
    private async void BtnScanStart_Click(object? sender, EventArgs e)
    {
        if (_scanRunning) return;
        if (!ValidateSettings(out var err))
        {
            MessageBox.Show(this, err, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        await RunScanAsync(embedArtwork: true);
    }

    // Scan report-only
    private async void BtnScanReportOnly_Click(object? sender, EventArgs e)
    {
        if (_scanRunning) return;
        if (!ValidateSettings(out var err))
        {
            MessageBox.Show(this, err, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        await RunScanAsync(embedArtwork: false);
    }

    private async Task RunScanAsync(bool embedArtwork)
    {
        _scanRunning = true;
        SetButtonSoftDisabled(btnScanStart, true);
        SetButtonSoftDisabled(btnScanReportOnly, true);

        // Ensure the progress control exists before using it
        EnsureProgressScanExists();
        SetProgressSafe(0);

        // Clear the progress label
        lblScanProgress.Text = "";
        lblScanProgress.Refresh();

        // Check if we have existing results in the grid
        bool hasExistingResults = gridScanLog.Rows.Count > 0;

        // Only clear the log if we're doing a report-only scan OR if embed mode has no existing results
        if (!embedArtwork || !hasExistingResults)
        {
            ClearScanLog();
        }

        try
        {
            var settings = _services.GetRequiredService<AppSettings>();
            var metadata = _services.GetRequiredService<ITrackMetadataService>();
            var lookup = _services.GetRequiredService<IArtworkLookupService>();
            var artwork = _services.GetRequiredService<IArtworkService>();

            // If embedding and we have existing results, process only those files
            if (embedArtwork && hasExistingResults)
            {
                await ProcessExistingResultsAsync(settings, metadata, lookup, artwork);
            }
            else
            {
                // Full scan of all files
                await PerformFullScanAsync(embedArtwork, settings, metadata, lookup, artwork);
            }
        }
        finally
        {
            _scanRunning = false;
            // Restore visual state and enabled state based on directory validity
            SetButtonSoftDisabled(btnScanStart, false);
            SetButtonSoftDisabled(btnScanReportOnly, false);
            btnScanStart.Enabled = _directoryValid;
            btnScanReportOnly.Enabled = _directoryValid;
            ApplyVisualState(btnScanStart);
            ApplyVisualState(btnScanReportOnly);
        }
    }

    private async Task PerformFullScanAsync(bool embedArtwork, AppSettings settings,
        ITrackMetadataService metadata, IArtworkLookupService lookup,
          IArtworkService artwork)
    {
        var mp3Files = Directory.GetFiles(txtMusicFolder.Text, "*.mp3", SearchOption.AllDirectories);
        int totalFiles = mp3Files.Length;
        int processed = 0;
        int filesNeedingWork = 0;

        // Process all files and show progress for each one
        foreach (var filePath in mp3Files)
        {
            var fileName = Path.GetFileName(filePath);

            // Update progress label to show current file
            lblScanProgress.Text = $"Processing {processed + 1}/{totalFiles}: {fileName}";
            lblScanProgress.Refresh();

            try
            {
                using var tfile = TagLib.File.Create(filePath);

                // Check if file is missing artwork OR any required tags
                var hasArt = tfile.Tag.Pictures is { Length: > 0 };
                var hasArtist = !string.IsNullOrWhiteSpace(tfile.Tag.FirstPerformer) ||
            !string.IsNullOrWhiteSpace(tfile.Tag.JoinedPerformers);
                var hasTitle = !string.IsNullOrWhiteSpace(tfile.Tag.Title);
                var hasAlbum = !string.IsNullOrWhiteSpace(tfile.Tag.Album);
                var hasAlbumArtist = tfile.Tag.AlbumArtists is { Length: > 0 } &&
            !string.IsNullOrWhiteSpace(tfile.Tag.AlbumArtists[0]);

                // Skip files that already have everything
                if (hasArt && hasArtist && hasTitle && hasAlbum && hasAlbumArtist)
                {
                    processed++;
                    UpdateProgressBar(processed, totalFiles);
                    continue;
                }

                // File needs processing
                filesNeedingWork++;

                // Read raw tag values for display (don't fill in missing values)
                string displayArtist = tfile.Tag.FirstPerformer?.Trim() ?? tfile.Tag.JoinedPerformers?.Trim() ?? "";
                string displayTitle = tfile.Tag.Title?.Trim() ?? "";
                string displayAlbum = tfile.Tag.Album?.Trim() ?? "";
                string artworkStatus = "";

                // Check if this entry already exists in the grid
                int existingRowIndex = FindScanLogEntry(fileName);

                var track = await metadata.ExtractTrackInfoAsync(filePath);

                if (!track.HasValidMetadata)
                {
                    artworkStatus = "N/A";

                    if (existingRowIndex >= 0)
                    {
                        UpdateScanLogEntry(existingRowIndex, artworkStatus);
                    }
                    else
                    {
                        AddScanLogEntry(fileName, displayArtist, displayTitle, displayAlbum, artworkStatus);
                    }
                    processed++;
                    UpdateProgressBar(processed, totalFiles);
                    continue;
                }

                // Use track info for processing (has extracted values from filename if needed)
                string artist = track.Artist;
                string title = track.Title;
                string album = track.Album;

                var coverUrl = await lookup.SearchForCoverArtAsync(track.Artist, track.Title);
                if (string.IsNullOrWhiteSpace(coverUrl))
                {
                    artworkStatus = "Not found";

                    if (existingRowIndex >= 0)
                    {
                        UpdateScanLogEntry(existingRowIndex, artworkStatus);
                    }
                    else
                    {
                        AddScanLogEntry(fileName, displayArtist, displayTitle, displayAlbum, artworkStatus);
                    }
                    processed++;
                    UpdateProgressBar(processed, totalFiles);
                    continue;
                }

                if (embedArtwork)
                {
                    // Update album tag if missing
                    if (string.IsNullOrWhiteSpace(track.Album))
                    {
                        track.Album = settings.AlbumName;
                    }

                    // Update metadata tags before embedding (artist, title, album, albumartist)
                    await metadata.UpdateTrackMetadataAsync(track);

                    // Download and embed artwork
                    await artwork.DownloadAndEmbedArtworkAsync(coverUrl!, filePath, (int)numArtworkSize.Value, (int)numJpegQuality.Value);
                    artworkStatus = "✓ Embedded";

                    if (existingRowIndex >= 0)
                    {
                        UpdateScanLogEntry(existingRowIndex, artworkStatus);
                        UpdateScanLogEntryAlbum(existingRowIndex, displayAlbum.Length > 0 ? displayAlbum : settings.AlbumName);
                    }
                    else
                    {
                        AddScanLogEntry(fileName, displayArtist, displayTitle, displayAlbum.Length > 0 ? displayAlbum : settings.AlbumName, artworkStatus);
                    }
                }
                else
                {
                    artworkStatus = "Available";

                    if (existingRowIndex >= 0)
                    {
                        UpdateScanLogEntry(existingRowIndex, artworkStatus);
                    }
                    else
                    {
                        AddScanLogEntry(fileName, displayArtist, displayTitle, displayAlbum, artworkStatus);
                    }
                }
            }
            catch (Exception ex)
            {
                filesNeedingWork++;
                string artworkStatus = $"Error: {ex.Message}";

                int existingRowIndex = FindScanLogEntry(fileName);
                if (existingRowIndex >= 0)
                {
                    UpdateScanLogEntry(existingRowIndex, artworkStatus);
                }
                else
                {
                    AddScanLogEntry(fileName, "", "", "", artworkStatus);
                }
            }

            processed++;
            UpdateProgressBar(processed, totalFiles);
        }

        // Safely set progress to 100 if control exists
        SetProgressSafe(100);

        // Show persistent summary message
        lblScanProgress.Text = $"Found {filesNeedingWork} out of {totalFiles} files missing tags or artwork";
        lblScanProgress.Refresh();
    }

    private async Task ProcessExistingResultsAsync(AppSettings settings,
      ITrackMetadataService metadata, IArtworkLookupService lookup,
        IArtworkService artwork)
    {
        int totalFiles = gridScanLog.Rows.Count;
        int processed = 0;
        int successCount = 0;

        foreach (DataGridViewRow row in gridScanLog.Rows)
        {
            if (row.IsNewRow) continue;

            var fileName = row.Cells["Filename"].Value?.ToString();
            if (string.IsNullOrEmpty(fileName)) continue;

            // Update progress label
            lblScanProgress.Text = $"Processing: {fileName} ({processed + 1}/{totalFiles})";
            lblScanProgress.Refresh();

            try
            {
                // Find the full file path
                var filePath = FindFileInDirectory(txtMusicFolder.Text, fileName);
                if (string.IsNullOrEmpty(filePath))
                {
                    row.Cells["Artwork"].Value = "Error: File not found";
                    processed++;
                    UpdateProgressBar(processed, totalFiles);
                    continue;
                }

                // Check current artwork status - skip only if already processed successfully
                var currentStatus = row.Cells["Artwork"].Value?.ToString() ?? "";

                // Skip files that were already successfully processed or have errors
                if (currentStatus == "✓ Processed" || currentStatus.StartsWith("Error:") || currentStatus == "N/A")
                {
                    processed++;
                    UpdateProgressBar(processed, totalFiles);
                    continue;
                }

                // Extract track info
                var track = await metadata.ExtractTrackInfoAsync(filePath);
                if (!track.HasValidMetadata)
                {
                    row.Cells["Artwork"].Value = "N/A";
                    processed++;
                    UpdateProgressBar(processed, totalFiles);
                    continue;
                }

                // Check if file already has artwork
                using var tfile = TagLib.File.Create(filePath);
                bool hasArtwork = tfile.Tag.Pictures is { Length: > 0 };

                // Search for artwork if missing
                string? coverUrl = null;
                if (!hasArtwork)
                {
                    coverUrl = await lookup.SearchForCoverArtAsync(track.Artist, track.Title);
                    if (string.IsNullOrWhiteSpace(coverUrl))
                    {
                        row.Cells["Artwork"].Value = "Not found";

                        // Still update tags even if artwork not found
                        if (string.IsNullOrWhiteSpace(track.Album))
                        {
                            track.Album = settings.AlbumName;
                        }
                        await metadata.UpdateTrackMetadataAsync(track);

                        // Update grid with new tag values
                        row.Cells["Artist"].Value = track.Artist;
                        row.Cells["Title"].Value = track.Title;
                        row.Cells["Album"].Value = track.Album;

                        successCount++;
                        processed++;
                        UpdateProgressBar(processed, totalFiles);
                        continue;
                    }
                }

                // Update album tag if missing
                if (string.IsNullOrWhiteSpace(track.Album))
                {
                    track.Album = settings.AlbumName;
                }

                // Update metadata tags
                await metadata.UpdateTrackMetadataAsync(track);

                // Embed artwork only if it was missing and we found a URL
                if (!hasArtwork && !string.IsNullOrEmpty(coverUrl))
                {
                    await artwork.DownloadAndEmbedArtworkAsync(coverUrl, filePath, (int)numArtworkSize.Value, (int)numJpegQuality.Value);
                }

                // Update all grid columns with the processed values
                row.Cells["Artist"].Value = track.Artist;
                row.Cells["Title"].Value = track.Title;
                row.Cells["Album"].Value = track.Album;
                row.Cells["Artwork"].Value = "✓ Processed";

                successCount++;
            }
            catch (Exception ex)
            {
                row.Cells["Artwork"].Value = $"Error: {ex.Message}";
            }

            processed++;
            UpdateProgressBar(processed, totalFiles);
        }

        // Safely set progress to 100 if control exists
        SetProgressSafe(100);

        // Show persistent summary message
        lblScanProgress.Text = $"Processed {successCount} out of {totalFiles} files to update tags and artwork";
        lblScanProgress.Refresh();
    }

    private string? FindFileInDirectory(string directory, string fileName)
    {
        try
        {
            var files = Directory.GetFiles(directory, fileName, SearchOption.AllDirectories);
            return files.Length > 0 ? files[0] : null;
        }
        catch
        {
            return null;
        }
    }

    private void UpdateProgressBar(int processed, int total)
    {
        if (total > 0)
        {
            // Calculate percentage correctly
            int percentage = (int)((double)processed / total * 100);
            SetProgressSafe(Math.Min(percentage, 100));

            // Force UI update periodically to keep responsive
            if (processed % 3 == 0)
            {
                Application.DoEvents();
            }
        }
    }

    private bool ValidateSettings(out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(txtMusicFolder.Text) || !Directory.Exists(txtMusicFolder.Text))
        {
            error = "Music folder is invalid or does not exist.";
            return false;
        }
        if (numArtworkSize.Value < 64 || numArtworkSize.Value > 4096)
        {
            error = "Artwork size must be between 64 and 4096.";
            return false;
        }
        if (numJpegQuality.Value < 1 || numJpegQuality.Value > 100)
        {
            error = "JPEG quality must be between 1 and 100.";
            return false;
        }
        if (chkEnableSpotify.Checked)
        {
            if (string.IsNullOrWhiteSpace(txtSpotifyClientId.Text) || string.IsNullOrWhiteSpace(txtSpotifyClientSecret.Text))
            {
                error = "Spotify Client ID/Secret are required when Spotify is enabled.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(txtSpotifyPlaylistId.Text))
            {
                error = "Spotify Playlist ID is required when Spotify is enabled.";
                return false;
            }
        }
        return true;
    }

    // Ensure the progressScan control exists and is added to the scan layout
    private void EnsureProgressScanExists()
    {
        if (progressScan != null) return;

        // Create control with same sizing as other progress bars
        progressScan = new SegmentedProgressBar
        {
            Dock = DockStyle.Top,
            Height = 39,
            Margin = new Padding(0, 0, 0, 16)
        };

        try
        {
            // Place into the reserved cell (column0, row3) of the scan TableLayoutPanel
            if (tableLayoutPanelScanMain != null)
            {
                // Avoid adding duplicate controls
                if (!tableLayoutPanelScanMain.Controls.Contains(progressScan))
                {
                    tableLayoutPanelScanMain.Controls.Add(progressScan, 0, 3);
                }
            }
            else
            {
                // Fallback: add to panelScan if layout not available
                panelScan?.Controls.Add(progressScan);
            }
        }
        catch
        {
            // Swallow exceptions during UI init to avoid crashing - methods using progress are defensive
        }
    }

    // Centralized safe progress setter to avoid NREs and clamp values
    private void SetProgressSafe(int value)
    {
        if (progressScan == null) return;
        try
        {
            progressScan.Value = Math.Clamp(value, 0, 100);
            progressScan.Refresh();
        }
        catch
        {
            // Ignore any unexpected exceptions updating UI
        }
    }
}
