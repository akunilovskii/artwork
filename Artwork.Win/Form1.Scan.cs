using Artwork.Core.Configuration;
using Artwork.Core.Services;
using Artwork.Models;
using Artwork.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace Artwork.Win;

public partial class Form1
{
    // Timeout for external/long-running calls (ms)
    private const int ExternalCallTimeoutMs = 30000;

    // Longer timeout for metadata operations on network shares (TagLib save can be slow)
    private const int MetadataOperationTimeoutMs = 120000; // 2 minutes for network I/O

    // Longer timeout for artwork operations (download + embed)
    private const int ArtworkOperationTimeoutMs = 120000; // 2 minutes

    // Semaphore to limit concurrent TagLib file I/O operations on network shares
    // Value of 1 means ONLY 1 file being saved at a time to avoid network saturation
    // With network I/O being the bottleneck, serializing saves is the most effective strategy
    private readonly SemaphoreSlim _tagLibSemaphore = new SemaphoreSlim(1);

    private async void BtnScanStart_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_scanRunning) return;
            if (!ValidateSettings(out var err))
            {
                MessageBox.Show(this, err, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            await RunScanAsync(embedArtwork: true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Error starting scan: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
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
                // Build a filename -> path index once (background thread) and pass it into processors.
                var fileIndex = await BuildFileIndexAsync(txtMusicFolder.Text);

                // Process existing results from grid (from previous Report Only scan)
                // If "Keep existing album name" is unchecked, process files individually
                // Otherwise, process files grouped by album
                if (!chkKeepExistingAlbum.Checked)
                {
                    await ProcessFilesIndividuallyAsync(settings, metadata, lookup, artwork, fileIndex, processExistingResults: true);
                }
                else
                {
                    await ProcessFilesByAlbumAsync(settings, metadata, lookup, artwork, fileIndex, processExistingResults: true);
                }
            }
            else
            {
                // Full scan of all files; PerformFullScanAsync now returns an index built from the enumerated files.
                var fileIndex = await PerformFullScanAsync(embedArtwork, settings, metadata, lookup, artwork);

                // If embed mode, process files after the full scan using the index we already built.
                if (embedArtwork)
                {
                    if (!chkKeepExistingAlbum.Checked)
                    {
                        await ProcessFilesIndividuallyAsync(settings, metadata, lookup, artwork, fileIndex, processExistingResults: false);
                    }
                    else
                    {
                        await ProcessFilesByAlbumAsync(settings, metadata, lookup, artwork, fileIndex, processExistingResults: false);
                    }
                }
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

    /// <summary>
    /// Enumerates mp3 files once (streaming) and performs the initial pass.
    /// Returns a filename -> list(full paths) index for later processing to avoid repeated directory scans.
    /// </summary>
    private async Task<Dictionary<string, List<string>>> PerformFullScanAsync(bool embedArtwork, AppSettings settings,
        ITrackMetadataService metadata, IArtworkLookupService lookup,
          IArtworkService artwork)
    {
        LogMessage("PerformFullScanAsync: Starting", writeToFile: true);

        // Use EnumerateFiles to avoid allocating a huge array; enumerate once and materialize to list for total count
        IEnumerable<string> mp3Enum;
        try
        {
            mp3Enum = Directory.EnumerateFiles(txtMusicFolder.Text, "*.mp3", SearchOption.AllDirectories);
        }
        catch
        {
            // If enumeration fails, return an empty index
            SetProgressSafe(100);
            lblScanProgress.Text = "Error enumerating music folder.";
            lblScanProgress.Refresh();
            LogMessage("PerformFullScanAsync: Error enumerating music folder", writeToFile: true);
            return new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        }

        var mp3Files = mp3Enum.ToList();
        int totalFiles = mp3Files.Count;
        int processed = 0;
        int filesNeedingWork = 0;

        LogMessage($"PerformFullScanAsync: Enumerated {totalFiles} files", writeToFile: true);

        // Build an index from the enumerated files so subsequent lookups are O(1)
        var fileIndex = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in mp3Files)
        {
            var fn = Path.GetFileName(p);
            if (!fileIndex.TryGetValue(fn, out var list))
            {
                list = new List<string>();
                fileIndex[fn] = list;
            }
            list.Add(p);
        }

        // Process all files and show progress for each one
        foreach (var filePath in mp3Files)
        {
            var fileName = Path.GetFileName(filePath);

            // Update progress label to show current file
            lblScanProgress.Text = $"Processing {processed + 1}/{totalFiles}: {fileName}";
            lblScanProgress.Refresh();

            try
            {
                LogMessage($"PerformFullScanAsync: Processing file {fileName}", writeToFile: false);

                // Read tags off the UI thread
                var tagSummary = await ReadTagSummaryAsync(filePath);

                // Check if file is missing artwork OR any required tags
                var hasArt = tagSummary.HasArtwork;
                var hasArtist = !string.IsNullOrWhiteSpace(tagSummary.FirstPerformer) || !string.IsNullOrWhiteSpace(tagSummary.JoinedPerformers);
                var hasTitle = !string.IsNullOrWhiteSpace(tagSummary.Title);
                var hasAlbum = !string.IsNullOrWhiteSpace(tagSummary.Album);
                var hasAlbumArtist = !string.IsNullOrWhiteSpace(tagSummary.AlbumArtist);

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
                string displayArtist = tagSummary.FirstPerformer?.Trim() ?? tagSummary.JoinedPerformers?.Trim() ?? "";
                string displayTitle = tagSummary.Title?.Trim() ?? "";
                string displayAlbum = tagSummary.Album?.Trim() ?? "";
                string displayAlbumArtist = tagSummary.AlbumArtist?.Trim() ?? "";
                string artworkStatus = "";

                // Extract track info - if checkbox is checked, don't extract from filename
                TrackInfo track;
                if (chkKeepExistingFilename.Checked)
                {
                    // Keep existing filename - use only file tags, don't extract from filename
                    track = new TrackInfo
                    {
                        FilePath = filePath,
                        Artist = displayArtist,
                        Title = displayTitle,
                        Album = displayAlbum,
                        AlbumArtist = displayAlbumArtist
                    };
                }
                else
                {
                    // Extract from filename if metadata is missing
                    track = await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.ExtractTrackInfoAsync(filePath)), $"metadata.ExtractTrackInfoAsync {fileName}", MetadataOperationTimeoutMs);
                }

                if (!track.HasValidMetadata)
                {
                    artworkStatus = "N/A";
                    // Always add new row during fresh scan
                    AddScanLogEntry(fileName, displayArtist, displayTitle, displayAlbum, displayAlbumArtist, artworkStatus);
                    processed++;
                    UpdateProgressBar(processed, totalFiles);
                    continue;
                }

                // Use track info for processing (has extracted values from filename if needed)
                string artist = track.Artist;
                string title = track.Title;
                string album = track.Album;

                if (embedArtwork)
                {
                    // For embed mode, we'll process files grouped by album later
                    // Just add to grid with placeholder status for now
                    artworkStatus = "Pending";
                    // Always add new row during fresh scan
                    AddScanLogEntry(fileName, displayArtist, displayTitle, displayAlbum, displayAlbumArtist, artworkStatus);
                }
                else
                {
                    // Report-only mode: just check if artwork exists, no lookup
                    artworkStatus = hasArt ? "Yes" : "No";
                    // Always add new row during fresh scan
                    AddScanLogEntry(fileName, displayArtist, displayTitle, displayAlbum, displayAlbumArtist, artworkStatus);
                }
            }
            catch (Exception ex)
            {
                filesNeedingWork++;
                string artworkStatus = $"Error: {ex.Message}";

                // Always add new row during fresh scan
                AddScanLogEntry(fileName, "", "", "", "", artworkStatus);
                LogMessage($"PerformFullScanAsync: Error processing {fileName}: {ex}", writeToFile: true);
            }

            processed++;
            UpdateProgressBar(processed, totalFiles);
        }

        // Ensure all rows are visible and accessible
        if (gridScanLog.Rows.Count > 0)
        {
            // Refresh the grid to ensure all rows are properly displayed
            gridScanLog.Refresh();
            // Scroll to top to show all rows are accessible
            gridScanLog.FirstDisplayedScrollingRowIndex = 0;
        }

        // Safely set progress to 100 if control exists
        SetProgressSafe(100);

        // Show persistent summary message with actual row count
        int actualRowCount = gridScanLog.Rows.Count;
        if (embedArtwork)
        {
            lblScanProgress.Text = $"Processed {filesNeedingWork} files ({actualRowCount} rows in grid)";
        }
        else
        {
            lblScanProgress.Text = $"Found {filesNeedingWork} out of {totalFiles} files missing tags or artwork ({actualRowCount} rows in grid)";
        }
        lblScanProgress.Refresh();

        LogMessage($"PerformFullScanAsync: Completed - files needing work: {filesNeedingWork}", writeToFile: true);

        // Return the index so later processing phases (embed) do not re-scan the disk
        return fileIndex;
    }

    private async Task ProcessFilesByAlbumAsync(AppSettings settings,
        ITrackMetadataService metadata, IArtworkLookupService lookup,
        IArtworkService artwork, Dictionary<string, List<string>>? fileIndex, bool processExistingResults = false)
    {
        LogMessage($"ProcessFilesByAlbumAsync: Starting (processExistingResults={processExistingResults})", writeToFile: true);

        // Group files by album name
        var filesByAlbum = new Dictionary<string, List<(string filePath, string fileName, int rowIndex, DataGridViewRow row)>>();
        int successCount = 0;

        for (int i = 0; i < gridScanLog.Rows.Count; i++)
        {
            var row = gridScanLog.Rows[i];
            if (row.IsNewRow) continue;

            var status = row.Cells["Artwork"].Value?.ToString() ?? "";

            // Filter based on whether we're processing existing results or fresh scan
            if (processExistingResults)
            {
                // When processing existing results, process ALL files in the DataGrid
                // regardless of their status. Files that were already successfully processed
                // are cleared from the grid, so we don't need to check status.
            }
            else
            {
                // Only process files with "Pending" status from fresh scan
                if (status != "Pending") continue;
            }

            var fileName = row.Cells["Filename"].Value?.ToString();
            if (string.IsNullOrEmpty(fileName)) continue;

            var filePath = FindFileInDirectory(txtMusicFolder.Text, fileName, fileIndex);
            if (string.IsNullOrEmpty(filePath))
            {
                if (processExistingResults)
                {
                    row.Cells["Artwork"].Value = "Error: File not found";
                }
                continue;
            }

            var album = row.Cells["Album"].Value?.ToString() ?? "";
            var artist = row.Cells["Artist"].Value?.ToString() ?? "";

            // Use album name as key, or use artist if album is empty
            string albumKey = string.IsNullOrWhiteSpace(album) ? settings.AlbumName : album;
            if (string.IsNullOrWhiteSpace(albumKey))
            {
                albumKey = artist; // Fallback to artist if no album name
            }

            if (!filesByAlbum.ContainsKey(albumKey))
            {
                filesByAlbum[albumKey] = new List<(string, string, int, DataGridViewRow)>();
            }

            filesByAlbum[albumKey].Add((filePath, fileName, i, row));
        }

        int totalAlbums = filesByAlbum.Count;
        int processedAlbums = 0;

        // Process each album
        foreach (var albumGroup in filesByAlbum)
        {
            string albumName = albumGroup.Key;
            var files = albumGroup.Value;

            processedAlbums++;
            lblScanProgress.Text = $"Processing album {processedAlbums}/{totalAlbums}: {albumName}";
            lblScanProgress.Refresh();

            LogMessage($"ProcessFilesByAlbumAsync: Album {albumName} with {files.Count} files", writeToFile: true);

            // Get artist from first file in album for lookup
            string? lookupArtist = null;
            string? lookupTitle = null;

            if (files.Count > 0)
            {
                try
                {
                    var firstTrack = await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.ExtractTrackInfoAsync(files[0].filePath)), $"metadata.ExtractTrackInfoAsync for album {albumName}", MetadataOperationTimeoutMs);
                    lookupArtist = firstTrack.Artist;
                    lookupTitle = firstTrack.Title;
                    LogMessage($"ProcessFilesByAlbumAsync: Extracted first track for album {albumName}: {lookupArtist} - {lookupTitle}", writeToFile: true);
                }
                catch (Exception ex)
                {
                    // If we can't get track info, try to get from grid
                    lookupArtist = files[0].row.Cells["Artist"].Value?.ToString();
                    lookupTitle = files[0].row.Cells["Title"].Value?.ToString();
                    LogMessage($"ProcessFilesByAlbumAsync: Failed to extract first track for album {albumName}: {ex}", writeToFile: true);
                }
            }

            // Do one lookup per album
            string? coverUrl = null;
            if (!string.IsNullOrWhiteSpace(lookupArtist) && !string.IsNullOrWhiteSpace(lookupTitle))
            {
                LogMessage($"ProcessFilesByAlbumAsync: Searching cover for {lookupArtist} - {lookupTitle}", writeToFile: true);
                try
                {
                    coverUrl = await ExecuteWithTimingAsync(() => lookup.SearchForCoverArtAsync(lookupArtist!, lookupTitle!), $"lookup.SearchForCoverArtAsync {albumName}");
                    LogMessage($"ProcessFilesByAlbumAsync: Lookup returned {(coverUrl == null ? "null" : coverUrl)} for album {albumName}", writeToFile: true);
                }
                catch (Exception ex)
                {
                    LogMessage($"ProcessFilesByAlbumAsync: Lookup error for album {albumName}: {ex}", writeToFile: true);
                }
            }

            // Apply the same cover to all files in this album
            foreach (var (filePath, fileName, rowIndex, row) in files)
            {
                try
                {
                    LogMessage($"ProcessFilesByAlbumAsync: Processing file {fileName} (row {rowIndex})", writeToFile: false);

                    // Extract track info
                    var track = await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.ExtractTrackInfoAsync(filePath)), $"metadata.ExtractTrackInfoAsync {fileName}", MetadataOperationTimeoutMs);
                    if (!track.HasValidMetadata)
                    {
                        row.Cells["Artwork"].Value = "N/A";
                        LogMessage($"ProcessFilesByAlbumAsync: Track has invalid metadata {fileName}", writeToFile: true);
                        continue;
                    }

                    // Check if file already has artwork
                    var tagSummary = await ReadTagSummaryAsync(filePath);
                    bool hasArtwork = tagSummary.HasArtwork;

                    // Update album tag if missing, unless checkbox is checked to keep existing
                    if (string.IsNullOrWhiteSpace(track.Album) && !chkKeepExistingAlbum.Checked)
                    {
                        track.Album = albumName;
                    }
                    // If checkbox is checked, keep the existing album name (don't overwrite)

                    // Copy Artist to AlbumArtist if AlbumArtist is missing
                    if (chkAlbumArtistVariousArtists.Checked)
                    {
                        track.AlbumArtist = "Various Artists";
                    }
                    else if (string.IsNullOrWhiteSpace(track.AlbumArtist))
                    {
                        track.AlbumArtist = track.Artist;
                    }

                    // Update metadata tags
                    await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.UpdateTrackMetadataAsync(track)), $"metadata.UpdateTrackMetadataAsync {fileName}", MetadataOperationTimeoutMs);

                    // Update grid with new tag values
                    row.Cells["Artist"].Value = track.Artist;
                    row.Cells["Title"].Value = track.Title;
                    row.Cells["Album"].Value = track.Album;
                    row.Cells["AlbumArtist"].Value = track.AlbumArtist ?? "";

                    // Embed artwork only if it was missing and we found a URL
                    if (!hasArtwork && !string.IsNullOrEmpty(coverUrl))
                    {
                        LogMessage($"ProcessFilesByAlbumAsync: Embedding artwork for {fileName} from {coverUrl}", writeToFile: true);
                        await ExecuteWithTimingAsync(() => Task.Run(async () => await artwork.DownloadAndEmbedArtworkAsync(coverUrl, filePath, (int)numArtworkSize.Value, (int)numJpegQuality.Value)), $"artwork.DownloadAndEmbedArtworkAsync {fileName}", ArtworkOperationTimeoutMs);
                        row.Cells["Artwork"].Value = "✓ Embedded";
                        successCount++;
                        LogMessage($"ProcessFilesByAlbumAsync: Embedded artwork for {fileName}", writeToFile: true);
                    }
                    else if (!hasArtwork)
                    {
                        row.Cells["Artwork"].Value = "Not found";
                        LogMessage($"ProcessFilesByAlbumAsync: No artwork found for {fileName}", writeToFile: true);
                    }
                    else
                    {
                        row.Cells["Artwork"].Value = "Yes"; // Already had artwork
                    }
                }
                catch (Exception ex)
                {
                    row.Cells["Artwork"].Value = $"Error: {ex.Message}";
                    LogMessage($"ProcessFilesByAlbumAsync: Error processing {fileName}: {ex}", writeToFile: true);
                }
            }
        }

        // Show summary message and set progress if processing existing results
        if (processExistingResults)
        {
            SetProgressSafe(100);
            lblScanProgress.Text = $"Processed {successCount} files to update tags and artwork";
            lblScanProgress.Refresh();
            LogMessage($"ProcessFilesByAlbumAsync: Completed - successCount={successCount}", writeToFile: true);
        }
    }

    private async Task ProcessFilesIndividuallyAsync(AppSettings settings,
        ITrackMetadataService metadata, IArtworkLookupService lookup,
        IArtworkService artwork, Dictionary<string, List<string>>? fileIndex, bool processExistingResults = false)
    {
        int successCount = 0;
        int totalFiles = 0;
        int processed = 0;

        LogMessage("ProcessFilesIndividuallyAsync: Starting", writeToFile: true);
        Application.DoEvents();

        // Count total files to process
        for (int i = 0; i < gridScanLog.Rows.Count; i++)
        {
            var row = gridScanLog.Rows[i];
            if (row.IsNewRow) continue;

            var status = row.Cells["Artwork"].Value?.ToString() ?? "";

            // Filter based on whether we're processing existing results or fresh scan
            if (processExistingResults)
            {
                // When processing existing results, process ALL files in the DataGrid
                // regardless of their status. Files that were already successfully processed
                // are cleared from the grid, so we don't need to check status.
            }
            else
            {
                // Only process files with "Pending" status from fresh scan
                if (status != "Pending") continue;
            }

            totalFiles++;
        }

        LogMessage($"ProcessFilesIndividuallyAsync: Found {totalFiles} files to process", writeToFile: true);
        Application.DoEvents();

        // Create a list of file processing tasks to enable parallel processing
        var fileTasks = new List<Task>();

        // Process each file individually with concurrent semaphore to limit network I/O
        for (int i = 0; i < gridScanLog.Rows.Count; i++)
        {
            var row = gridScanLog.Rows[i];
            if (row.IsNewRow) continue;

            var status = row.Cells["Artwork"].Value?.ToString() ?? "";

            // Filter based on whether we're processing existing results or fresh scan
            if (processExistingResults)
            {
                // When processing existing results, process ALL files in the DataGrid
                // regardless of their status. Files that were already successfully processed
                // are cleared from the grid, so we don't need to check status.
            }
            else
            {
                // Only process files with "Pending" status from fresh scan
                if (status != "Pending") continue;
            }

            var fileName = row.Cells["Filename"].Value?.ToString();
            if (string.IsNullOrEmpty(fileName))
            {
                continue;
            }

            var filePath = FindFileInDirectory(txtMusicFolder.Text, fileName, fileIndex);
            if (string.IsNullOrEmpty(filePath))
            {
                if (processExistingResults)
                {
                    row.Cells["Artwork"].Value = "Error: File not found";
                }
                continue;
            }

            // Create a task for this file without awaiting yet
            var fileTask = ProcessSingleFileAsync(settings, metadata, lookup, artwork, filePath, fileName, row, processed, totalFiles);
            fileTasks.Add(fileTask);

            // Update progress for UI every 3 files
            if (fileTasks.Count % 3 == 0 || fileTasks.Count == totalFiles)
            {
                await Task.WhenAny(fileTasks.Where(t => !t.IsCompleted).DefaultIfEmpty(Task.CompletedTask));
                Application.DoEvents();
            }
        }

        // Wait for all file processing tasks to complete
        await Task.WhenAll(fileTasks);

        // Show summary message and set progress if processing existing results
        if (processExistingResults)
        {
            // Count successful embeds
            successCount = 0;
            for (int i = 0; i < gridScanLog.Rows.Count; i++)
            {
                var row = gridScanLog.Rows[i];
                if (!row.IsNewRow && row.Cells["Artwork"].Value?.ToString() == "✓ Embedded")
                {
                    successCount++;
                }
            }

            SetProgressSafe(100);
            lblScanProgress.Text = $"Processed {successCount} files to update tags and artwork";
            lblScanProgress.Refresh();
            LogMessage($"ProcessFilesIndividuallyAsync: Completed - Processed {successCount} files successfully", writeToFile: true);
        }
    }

    /// <summary>
    /// Process a single file with semaphore-controlled access to TagLib file I/O
    /// </summary>
    private async Task ProcessSingleFileAsync(AppSettings settings,
        ITrackMetadataService metadata, IArtworkLookupService lookup,
        IArtworkService artwork, string filePath, string fileName, DataGridViewRow row,
        int processed, int totalFiles)
    {
        try
        {
            LogMessage($"ProcessFilesIndividuallyAsync: Processing {fileName} at path {filePath}", writeToFile: true);

            // Extract track info (not limited by semaphore - read-only)
            Application.DoEvents();
            var track = await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.ExtractTrackInfoAsync(filePath)), $"metadata.ExtractTrackInfoAsync {fileName}", MetadataOperationTimeoutMs);
            LogMessage($"ProcessFilesIndividuallyAsync: Extracted track for {fileName}: {track.Artist} - {track.Title}", writeToFile: true);

            if (!track.HasValidMetadata)
            {
                row.Cells["Artwork"].Value = "N/A";
                LogMessage($"ProcessFilesIndividuallyAsync: Track has invalid metadata for {fileName}", writeToFile: true);
                return;
            }

            // Check if file already has artwork
            Application.DoEvents();
            var tagSummary = await ReadTagSummaryAsync(filePath);
            bool hasArtwork = tagSummary.HasArtwork;
            LogMessage($"ProcessFilesIndividuallyAsync: hasArtwork={hasArtwork} for {fileName}", writeToFile: true);

            // Update album tag if missing, unless checkbox is checked to keep existing
            if (string.IsNullOrWhiteSpace(track.Album) && !chkKeepExistingAlbum.Checked)
            {
                track.Album = settings.AlbumName ?? "";
            }

            // Copy Artist to AlbumArtist if AlbumArtist is missing
            if (chkAlbumArtistVariousArtists.Checked)
            {
                track.AlbumArtist = "Various Artists";
            }
            else if (string.IsNullOrWhiteSpace(track.AlbumArtist))
            {
                track.AlbumArtist = track.Artist;
            }

            // Do artwork lookup for this individual file
            string? coverUrl = null;
            if (!string.IsNullOrWhiteSpace(track.Artist) && !string.IsNullOrWhiteSpace(track.Title))
            {
                Application.DoEvents();
                LogMessage($"ProcessFilesIndividuallyAsync: Looking up artwork for {track.Artist} - {track.Title}", writeToFile: true);
                coverUrl = await ExecuteWithTimingAsync(() => lookup.SearchForCoverArtAsync(track.Artist, track.Title), $"lookup.SearchForCoverArtAsync {fileName}");
                LogMessage($"ProcessFilesIndividuallyAsync: Lookup returned {(coverUrl == null ? "null" : coverUrl)} for {fileName}", writeToFile: true);
            }

            // Update metadata tags with semaphore to limit concurrent file writes
            Application.DoEvents();
            await _tagLibSemaphore.WaitAsync();
            try
            {
                await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.UpdateTrackMetadataAsync(track)), $"metadata.UpdateTrackMetadataAsync {fileName}", MetadataOperationTimeoutMs);
                LogMessage($"ProcessFilesIndividuallyAsync: Updated metadata for {fileName}", writeToFile: true);
            }
            finally
            {
                _tagLibSemaphore.Release();
            }

            // Update grid with new tag values
            row.Cells["Artist"].Value = track.Artist;
            row.Cells["Title"].Value = track.Title;
            row.Cells["Album"].Value = track.Album;
            row.Cells["AlbumArtist"].Value = track.AlbumArtist ?? "";

            // Embed artwork only if it was missing and we found a URL
            if (!hasArtwork && !string.IsNullOrEmpty(coverUrl))
            {
                Application.DoEvents();
                LogMessage($"ProcessFilesIndividuallyAsync: Downloading and embedding artwork for {fileName} from {coverUrl}", writeToFile: true);

                // Use combined metadata + artwork method to avoid double-opens on network drives
                await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.UpdateTrackMetadataAndEmbedArtworkAsync(track, coverUrl, (int)numArtworkSize.Value, (int)numJpegQuality.Value, artwork, _tagLibSemaphore)), $"metadata.UpdateTrackMetadataAndEmbedArtworkAsync {fileName}", ArtworkOperationTimeoutMs);
                row.Cells["Artwork"].Value = "✓ Embedded";
                LogMessage($"ProcessFilesIndividuallyAsync: Embedded artwork for {fileName}", writeToFile: true);
            }
            else if (!hasArtwork)
            {
                // No artwork found - still need to save metadata
                Application.DoEvents();
                LogMessage($"ProcessFilesIndividuallyAsync: No artwork found, saving metadata for {fileName}", writeToFile: true);
                await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.UpdateTrackMetadataAndEmbedArtworkAsync(track, null, (int)numArtworkSize.Value, (int)numJpegQuality.Value, artwork, _tagLibSemaphore)), $"metadata.UpdateTrackMetadataAsync {fileName}", MetadataOperationTimeoutMs);
                row.Cells["Artwork"].Value = "Not found";
                LogMessage($"ProcessFilesIndividuallyAsync: No artwork found for {fileName}", writeToFile: true);
            }
            else
            {
                // File already has artwork - still need to save metadata
                Application.DoEvents();
                LogMessage($"ProcessFilesIndividuallyAsync: File already has artwork, saving metadata for {fileName}", writeToFile: true);
                await ExecuteWithTimingAsync(() => Task.Run(async () => await metadata.UpdateTrackMetadataAsync(track)), $"metadata.UpdateTrackMetadataAsync {fileName}", MetadataOperationTimeoutMs);
                row.Cells["Artwork"].Value = "Yes";
            }

            processed++;
            lblScanProgress.Text = $"Processing {processed}/{totalFiles}: {fileName}";
            lblScanProgress.Refresh();
        }
        catch (Exception ex)
        {
            LogMessage($"ProcessFilesIndividuallyAsync: ERROR processing {fileName}: {ex}", writeToFile: true);
            row.Cells["Artwork"].Value = $"Error: {ex.Message}";
        }

        Application.DoEvents();
    }

    /// <summary>
    /// Build a filename -> full path(s) index on a background thread.
    /// Uses EnumerateFiles to stream the filesystem and avoid big temporary arrays when possible.
    /// </summary>
    private Task<Dictionary<string, List<string>>> BuildFileIndexAsync(string rootDirectory)
    {
        LogMessage($"BuildFileIndexAsync: Starting for {rootDirectory}", writeToFile: true);
        return Task.Run(() =>
        {
            var dict = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var path in Directory.EnumerateFiles(rootDirectory, "*.mp3", SearchOption.AllDirectories))
                {
                    var fn = Path.GetFileName(path);
                    if (!dict.TryGetValue(fn, out var list))
                    {
                        list = new List<string>();
                        dict[fn] = list;
                    }
                    list.Add(path);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"BuildFileIndexAsync: error enumerating files: {ex.Message}");
                LogMessage($"BuildFileIndexAsync: error enumerating files: {ex}", writeToFile: true);
            }
            LogMessage($"BuildFileIndexAsync: Completed, found {dict.Count} unique filenames", writeToFile: true);
            return dict;
        });
    }

    /// <summary>
    /// Lookup helper that prefers a prebuilt index to avoid repeated directory traversals.
    /// </summary>
    private string? FindFileInDirectory(string directory, string fileName, Dictionary<string, List<string>>? index = null)
    {
        try
        {
            if (index != null)
            {
                if (index.TryGetValue(fileName, out var list) && list.Count > 0)
                {
                    return list[0];
                }
                // try case-insensitive fallback
                var key = index.Keys.FirstOrDefault(k => string.Equals(k, fileName, StringComparison.OrdinalIgnoreCase));
                if (key != null && index.TryGetValue(key, out var alt) && alt.Count > 0)
                {
                    return alt[0];
                }
                return null;
            }

            // Fallback: single Directory.GetFiles call (still expensive) if no index provided
            var files = Directory.GetFiles(directory, fileName, SearchOption.AllDirectories);
            return files.Length > 0 ? files[0] : null;
        }
        catch (Exception ex)
        {
            LogMessage($"FindFileInDirectory: error finding {fileName}: {ex}", writeToFile: true);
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

    // Small DTO summarizing TagLib file read performed off the UI thread
    private record TagSummary(bool HasArtwork, string? FirstPerformer, string? JoinedPerformers, string? Title, string? Album, string? AlbumArtist);

    // Read tag information on a background thread to avoid blocking the UI thread
    private Task<TagSummary> ReadTagSummaryAsync(string filePath)
    {
        return Task.Run(() =>
        {
            try
            {
                using var tfile = TagLib.File.Create(filePath);
                var first = tfile.Tag.FirstPerformer;
                var joined = tfile.Tag.JoinedPerformers;
                var title = tfile.Tag.Title;
                var album = tfile.Tag.Album;
                var albumArtist = tfile.Tag.AlbumArtists is { Length: > 0 } ? tfile.Tag.AlbumArtists[0] : first;
                var hasArt = tfile.Tag.Pictures is { Length: > 0 };
                return new TagSummary(hasArt, first, joined, title, album, albumArtist);
            }
            catch (Exception ex)
            {
                LogMessage($"ReadTagSummaryAsync: error reading tags for {filePath}: {ex}", writeToFile: true);
                return new TagSummary(false, null, null, null, null, null);
            }
        });
    }

    // Execute a Task<T> with timing, timeout and logging
    private async Task<T> ExecuteWithTimingAsync<T>(Func<Task<T>> func, string description, int timeoutMs = ExternalCallTimeoutMs)
    {
        LogMessage($"START: {description}", writeToFile: true);
        var sw = Stopwatch.StartNew();
        // Call the provided async function directly to let it use async I/O without consuming threadpool threads
        var task = func();
        var completed = await Task.WhenAny(task, Task.Delay(timeoutMs));
        if (completed != task)
        {
            LogMessage($"TIMEOUT: {description} after {timeoutMs}ms", writeToFile: true);
            throw new TimeoutException($"Operation timed out: {description}");
        }
        try
        {
            var result = await task; // already completed
            sw.Stop();
            LogMessage($"DONE: {description} in {sw.ElapsedMilliseconds}ms", writeToFile: true);
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            LogMessage($"ERROR: {description} after {sw.ElapsedMilliseconds}ms: {ex}", writeToFile: true);
            throw;
        }
    }

    // Execute a Task (non-generic) with timing, timeout and logging
    private async Task ExecuteWithTimingAsync(Func<Task> func, string description, int timeoutMs = ExternalCallTimeoutMs)
    {
        LogMessage($"START: {description}", writeToFile: true);
        var sw = Stopwatch.StartNew();
        // Call the provided async function directly to let it use async I/O without consuming threadpool threads
        var task = func();
        var completed = await Task.WhenAny(task, Task.Delay(timeoutMs));
        if (completed != task)
        {
            LogMessage($"TIMEOUT: {description} after {timeoutMs}ms", writeToFile: true);
            throw new TimeoutException($"Operation timed out: {description}");
        }
        try
        {
            await task; // already completed
            sw.Stop();
            LogMessage($"DONE: {description} in {sw.ElapsedMilliseconds}ms", writeToFile: true);
        }
        catch (Exception ex)
        {
            sw.Stop();
            LogMessage($"ERROR: {description} after {sw.ElapsedMilliseconds}ms: {ex}", writeToFile: true);
            throw;
        }
    }

    // Logging helper method - only writes to Debug output for performance
    private void LogMessage(string message, bool writeToFile = false)
    {
        try
        {
            var threadId = Environment.CurrentManagedThreadId;
            string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{threadId}] {message}";

            // To avoid severe slowdowns when running under debugger (Visual Studio Output window),
            // only write verbose logs when not attached. When debugger is attached, emit only
            // important messages (ERROR or TIMEOUT) to keep output responsive.
            if (Debugger.IsAttached)
            {
                if (message.Contains("ERROR") || message.Contains("TIMEOUT"))
                {
                    Debug.WriteLine(logEntry);
                }
                // otherwise skip verbose output while debugging
            }
            else
            {
                Debug.WriteLine(logEntry);
            }

            // No file logging per user request.
        }
        catch
        {
            // Ignore all logging errors
        }
    }
}