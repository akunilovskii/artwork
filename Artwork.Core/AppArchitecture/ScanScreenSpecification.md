# Scan Screen Layout and Functionality Specification

## Layout Structure

### Overall Container: panelScan
- **Type:** Panel
- **Dock:** Fill
- **BackColor:** White
- **BorderStyle:** FixedSingle (thin grey border)
- **Padding:**24px all sides (left, top, right, bottom)
- **Location:** Point(406,128) in tableLayoutPanelMain
- **Size:** Size(1544,1152)

### Main Layout: tableLayoutPanelScanMain
- **Type:** TableLayoutPanel
- **Parent:** panelScan
- **Dock:** Fill
- **Location:** Point(24,24) - positioned by parent padding
- **Size:** Size(1496,1064) - parent size minus padding
- **Margin:** Padding(0) - no additional margins
- **Rows:**5
- **Columns:**1 (full width,100%)
- **Row Styles:**
1. Row0: AutoSize (Input fields table - height determined by content)
2. Row1: Absolute76px (Action buttons container with padding)
3. Row2: AutoSize (Progress label - dynamic height)
4. Row3: AutoSize (Progress bar - fixed at32px)
5. Row4: Percent100% (Scan log grid - fills remaining space)

---

## Row0: Input Fields Section

### Container: tableLayoutPanelScanInputs
- **Type:** TableLayoutPanel
- **Dock:** Top
- **AutoSize:** true
- **Location:** Point(0,0)
- **Size:** Size(1496,144) - calculated by AutoSize
- **Margin:** Padding(0) - no cell margins
- **Padding:** Padding(24,24,24,0) -24px left/top/right,0px bottom
- **Columns:**2
- **Column Styles:**
 - Column0: AutoSize (labels - width determined by longest label: "Filename pattern:")
 - Column1: Percent100% (text fields - stretches to fill remaining width)
- **Rows:**3 (all AutoSize)

#### Row0 - Music Folder
- **Column0: lblMusicFolder**
 - Text: "Music folder:"
 - Font: Segoe UI,10pt Regular
- ForeColor: rgb(60,60,60)
 - AutoSize: true
 - Anchor: AnchorStyles.Left (vertically centered)
 - Location: Point(24,32) - including padding offset
- Size: Size(110,28) - AutoSize calculated
 - Margin: Padding(0,8,16,8) -8px top/bottom,16px right spacing
 - TextAlign: ContentAlignment.MiddleLeft
 
- **Column1: txtMusicFolder**
 - Type: TextBox
 - ReadOnly: true
 - Cursor: Cursors.Hand (acts as clickable button)
 - BorderStyle: BorderStyle.FixedSingle
 - Dock: DockStyle.Fill
 - Font: Segoe UI,9pt Regular
 - Location: Point(190,32) - after label + label margin
 - Size: Size(1282,32) - fills remaining column width
 - MaximumSize: Size(0,32) - height constrained to32px
 - Margin: Padding(0,8,0,8) -8px top/bottom, no horizontal
 - TabIndex:0
 - Click Event: Opens folder browser dialog (BtnOpenScanFolder_Click)

#### Row1 - Filename Pattern
- **Column0: lblScanPattern**
 - Text: "Filename pattern:"
 - Font: Segoe UI,10pt Regular
 - ForeColor: rgb(60,60,60)
 - AutoSize: true
 - Anchor: AnchorStyles.Left (vertically centered)
 - Location: Point(24,80)
 - Size: Size(150,28) - AutoSize calculated (longest label)
 - Margin: Padding(0,8,16,8)
 - TextAlign: ContentAlignment.MiddleLeft
 
- **Column1: txtScanPattern**
 - Type: TextBox
 - Dock: DockStyle.Fill
 - Font: Segoe UI,9pt Regular
 - Location: Point(190,32) - aligned with txtMusicFolder
 - Size: Size(1282,32)
 - MaximumSize: Size(0,32)
 - Margin: Padding(0,8,0,8)
 - TabIndex:2
 - Default Value: "%artist% - %title%"
 - TextChanged Event: Debounced auto-save (3000ms delay)

#### Row2 - Album Name
- **Column0: lblScanAlbum**
 - Text: "Album name:"
 - Font: Segoe UI,10pt Regular
 - ForeColor: rgb(60,60,60)
 - AutoSize: true
 - Anchor: AnchorStyles.Left (vertically centered)
 - Location: Point(24,128)
 - Size: Size(118,28) - AutoSize calculated
 - Margin: Padding(0,8,16,8)
 - TextAlign: ContentAlignment.MiddleLeft
 
- **Column1: txtScanAlbum**
 - Type: TextBox
 - Dock: DockStyle.Fill
 - Font: Segoe UI,9pt Regular
 - Location: Point(190,80)
 - Size: Size(1282,32)
 - MaximumSize: Size(0,32)
 - Margin: Padding(0,8,0,8)
 - TabIndex:4
 - TextChanged Event: Debounced auto-save (3000ms delay)

---

## Row1: Action Buttons Section

### Container: tableLayoutPanelScanButtons
- **Type:** TableLayoutPanel
- **Dock:** DockStyle.Fill
- **Location:** Point(0,144) - after input section
- **Size:** Size(1496,76) - absolute row height
- **Margin:** Padding(0,16,0,0) -16px top spacing from input section
- **Padding:** Padding(24,0,24,0) -24px left/right to match input section
- **Columns:**2
- **Column Styles:**
 - Column0: Percent50%
 - Column1: Percent50%
- **Rows:**1
- **Row Style:** Percent100% (fills the76px container height)

#### Column0: Report Only Button
- **Control:** btnScanReportOnly
- **Text:** "Report Only"
- **Dock:** DockStyle.Fill
- **BackColor:** rgb(33,150,243) (ColorPrimaryBlue)
- **ForeColor:** Color.White
- **Font:** Segoe UI,9pt, FontStyle.Bold
- **FlatStyle:** FlatStyle.Flat
- **FlatAppearance.BorderSize:**0
- **Location:** Point(24,8) - including padding and margin offsets
- **Size:** Size(718,60) -50% of container minus margins
- **Margin:** Padding(0,8,6,8) -8px top/bottom,6px right spacing,0px left
- **TabIndex:**0
- **Rounded Corners:**8px radius (applied via SetRoundedButtonRegion in Form1_Load)
- **Click Event:** BtnScanReportOnly_Click (runs scan without embedding artwork)
- **Enabled:** Bound to `_directoryValid` state

#### Column1: Scan + Embed Button
- **Control:** btnScanStart
- **Text:** "Scan + Embed"
- **Dock:** DockStyle.Fill
- **BackColor:** rgb(103,58,183) (ColorDeepPurple)
- **ForeColor:** Color.White
- **Font:** Segoe UI,9pt, FontStyle.Bold
- **FlatStyle:** FlatStyle.Flat
- **FlatAppearance.BorderSize:**0
- **Location:** Point(754,8)
- **Size:** Size(718,60) -50% of container minus margins
- **Margin:** Padding(6,8,0,8) -8px top/bottom,6px left spacing,0px right
- **TabIndex:**1
- **Rounded Corners:**8px radius (applied via SetRoundedButtonRegion in Form1_Load)
- **Click Event:** BtnScanStart_Click (runs scan and embeds artwork)
- **Enabled:** Bound to `_directoryValid` state

**Button Spacing Details:**
- Total gap between buttons:12px (6px from left button right margin +6px from right button left margin)
- Vertical padding:8px top and bottom prevents clipping of rounded corners
- Both buttons have identical height (60px) and equal widths (50% each)

##### Disabled-state Styling (Scan Buttons)
- Disabled background uses a faded variant of each button’s base color (blended ~65% toward neutral grey `#D2D2D2`).
- Disabled text is a lighter shade than the disabled background (lightened ~20%) to maintain readability.
- No hover or pressed visual changes while disabled.
- Rounded corners remain unchanged.
- Behavior is applied consistently via centralized styling helpers and updates immediately on `EnabledChanged`.
- During scan, a soft-disabled state is used to prevent WinForms from forcing black text:
 - Buttons remain `Enabled = true` but are visually disabled (`BackColor = disabledBg`, `ForeColor = disabledFg`).
 - `_scanRunning` guards click handlers to prevent interaction.
 - Cursor shows `Cursors.No` and `TabStop = false` to indicate non-interactive state.
 - Original hover/pressed colors and TabStop are restored after the scan.
- **Primary Blue Disabled (example):** `#A7C6EA`
- **Deep Purple Disabled (example):** `#D1B2E2`

Implementation detail: derived colors are computed in code so each themed button (Primary Blue or Deep Purple) fades to its own disabled tone.

---

## Row2: Progress Label Section

### Control: lblScanProgress
- **Type:** Label
- **AutoSize:** true
- **Dock:** DockStyle.Fill
- **Location:** Point(24,236) - calculated position after buttons
- **Size:** Size(1448,32) - width fills container, height AutoSize
- **Margin:** Padding(24,16,24,4) -24px horizontal,16px top,4px bottom
- **Font:** Segoe UI,9pt Regular
- **ForeColor:** rgb(60,60,60)
- **TextAlign:** ContentAlignment.MiddleLeft
- **TabIndex:**2
- **Text States:**
 - Initial: "" (empty string)
 - During scan: "Processing: {filename} ({current}/{total})"
 - After scan: "Found {count} out of {total} files missing tags or artwork"

---

## Row3: Progress Bar Section

### Control: progressScan
- **Type:** SegmentedProgressBar (custom control)
- **Dock:** DockStyle.Fill
- **Location:** Point(24,272)
- **Size:** Size(1448,32) - fixed height from AutoSize
- **Margin:** Padding(24,0,24,0) -24px horizontal, no vertical (tight to label)
- **TabIndex:**3
- **Value Range:**0-100 (percentage)
- **Behavior:** Updates in real-time as percentage of files processed

---

## Row4: Scan Log Grid Section

### Control: gridScanLog
- **Type:** DataGridView
- **Dock:** DockStyle.Fill
- **Location:** Point(24,320)
- **Size:** Size(1448,720) - fills remaining vertical space
- **Margin:** Padding(24,16,24,24) -24px horizontal,16px top,24px bottom
- **BackgroundColor:** Color.White
- **BorderStyle:** BorderStyle.FixedSingle
- **Font:** Segoe UI,9pt Regular
- **AllowUserToAddRows:** false
- **AllowUserToDeleteRows:** false
- **AllowUserToResizeRows:** false
- **AutoSizeColumnsMode:** DataGridViewAutoSizeColumnsMode.Fill
- **MultiSelect:** false
- **ReadOnly:** true
- **RowHeadersVisible:** false
- **RowHeadersWidth:**51 (not visible)
- **SelectionMode:** DataGridViewSelectionMode.FullRowSelect
- **RowTemplate.Height:**32px
- **TabIndex:**4

### Columns Configuration
1. **Filename** (DataPropertyName: "Filename")
 - FillWeight:30%
 - MinimumWidth:100px
2. **Artist** (DataPropertyName: "Artist")
 - FillWeight:20%
 - MinimumWidth:80px
3. **Title** (DataPropertyName: "Title")
 - FillWeight:20%
 - MinimumWidth:80px
4. **Album** (DataPropertyName: "Album")
 - FillWeight:15%
 - MinimumWidth:60px
5. **Artwork** (DataPropertyName: "Artwork")
 - FillWeight:15%
 - MinimumWidth:80px

### Grid Styling
- **ColumnHeadersDefaultCellStyle:**
 - BackColor: rgb(240,240,240)
 - ForeColor: rgb(50,50,50)
 - Font: Segoe UI,9pt, Bold
 - SelectionBackColor: rgb(240,240,240) (headers don't change when selected)
 
- **DefaultCellStyle:**
 - SelectionBackColor: rgb(33,150,243) (ColorPrimaryBlue)
 - SelectionForeColor: Color.White
 - Padding: Padding(2)
 
- **AlternatingRowsDefaultCellStyle:**
 - BackColor: rgb(250,250,250) (very light grey)

---

## Border and Spacing Specifications

### Panel Borders
- **sidebar:** BorderStyle.FixedSingle (grey border on all sides)
- **header:** BorderStyle.FixedSingle (grey border on all sides)
- **panelScan:** BorderStyle.FixedSingle (grey border on all sides)
- **panelSettings:** No border (default None)
- **panelSpotify:** No border (default None)
- **panelReport:** No border (default None)

### Main Layout Margins
All content panels have `Margin: Padding(0)` in tableLayoutPanelMain to create seamless borders between sections.

### Rounded Button Implementation
Buttons get rounded corners via `SetRoundedButtonRegion()` method called in `Form1_Load`:
```csharp
private static void SetRoundedButtonRegion(Button btn, int radius =8)
{
 // Creates GraphicsPath with8px radius arcs at each corner
 // Subscribes to Resize event to maintain rounded corners on size changes
 // Applied to: btnScanStart, btnScanReportOnly, btnSaveSettings, 
 // btnTestSpotify, btnSpotifyDiscover, btnSpotifyAddSelected
}
```

### Critical Form Load Event
**Form1.Designer.cs must include:**
```csharp
// Form1
// 
AutoScaleDimensions = new SizeF(13F,32F);
AutoScaleMode = AutoScaleMode.Font;
ClientSize = new Size(1950,1280);
Controls.Add(content);
Margin = new Padding(5,5,5,5);
Name = "Form1";
Text = "Artwork Scanner";
Load += Form1_Load; // ← CRITICAL: Applies rounded corners to buttons
```

Without the `Load += Form1_Load;` event, buttons will not have rounded corners.

---

## Functionality

### Initialization (Form1 Constructor)
1. Call `ConfigureScanGrid()` to set up grid columns and styling
2. Make txtMusicFolder clickable:
 - Set `ReadOnly = true`
 - Set `BorderStyle = BorderStyle.FixedSingle`
 - Set `Cursor = Cursors.Hand`
 - Bind `Click` event to `BtnOpenScanFolder_Click`
3. Call `BuildHardcodedSettingsUI()` to construct settings layout
4. Call `BuildSpotifyUI()` to construct Spotify layout
5. Initialize debounce timers:
 - `_patternDebounceTimer.Interval =3000` (3 seconds)
 - `_albumDebounceTimer.Interval =3000` (3 seconds)
6. Wire up debounce timer tick events for auto-save
7. Wire up TextChanged events:
 - `txtScanPattern.TextChanged += TxtScanPattern_TextChanged`
 - `txtScanAlbum.TextChanged += TxtScanAlbum_TextChanged`
8. Wire up button click events:
 - `btnScanStart.Click += BtnScanStart_Click`
 - `btnScanReportOnly.Click += BtnScanReportOnly_Click`
9. Set application icon from resources
10. Call `InitializeNavButtons()` to setup navigation
11. Set `_isBindingSettings = true`
12. Call `BindSettingsToUi()` to populate initial values
13. Set `_isBindingSettings = false`
14. Call `UpdateScanFolderDisplay()` to show current music folder path
15. Call `ShowView("Scan")` to ensure initial view

### Form Load Event (Form1_Load)
**Called automatically after constructor completes:**
1. Call `ApplyRoundedCornersToButtons()` to apply8px rounded corners to all action buttons

### Music Folder Selection (BtnOpenScanFolder_Click)
1. Create `FolderBrowserDialog` with description "Select Music Folder"
2. If `txtMusicFolder.Text` is a valid directory, set `dialog.SelectedPath` to it
3. Else if `txtSettingsMusicFolder.Text` is valid, use that as initial path
4. Show dialog with `this` as parent
5. If user selects folder (DialogResult.OK):
 - Build settings from UI via `BuildSettingsFromUi()`
 - Override `MusicFolder` property with `dialog.SelectedPath`
 - Call `PersistSettings(newSettings)` to save
 - Update `txtMusicFolder.Text` with new path
 - If `txtSettingsMusicFolder` exists, update its text too
 - Call `ValidateDirectoryAndUpdateUI()`
6. Catch and display any exceptions with MessageBox

### Directory Validation (ValidateDirectoryAndUpdateUI)
1. Get current `AppSettings` from `_services` DI container
2. Check if `MusicFolder` is not null/empty AND directory exists:
 - `_directoryValid = !string.IsNullOrWhiteSpace(s.MusicFolder) && Directory.Exists(s.MusicFolder)`
3. Set button enabled states:
 - `btnScanStart.Enabled = _directoryValid`
 - `btnScanReportOnly.Enabled = _directoryValid`

### Report Only Scan (BtnScanReportOnly_Click)
1. Call `ValidateSettings()` to check configuration
2. If validation fails, show error MessageBox and return
3. Call `await RunScanAsync(embedArtwork: false)`

### Full Scan + Embed (BtnScanStart_Click)
1. Call `ValidateSettings()` to check configuration
2. If validation fails, show error MessageBox and return
3. Call `await RunScanAsync(embedArtwork: true)`

### Main Scan Logic (RunScanAsync)
**Parameters:**
- `embedArtwork` (bool): Whether to embed artwork or just report

**Process:**
1. Apply soft-disabled visuals and block interactions:
 - Set `_scanRunning = true` (guards click handlers)
 - `SetButtonSoftDisabled(btnScanStart, true)`
 - `SetButtonSoftDisabled(btnScanReportOnly, true)`
 - Progress bar: reset to0 and refresh
2. Clear progress label: `lblScanProgress.Text = ""`
3. Check grid state:
 - If `embedArtwork = true` AND `gridScanLog.Rows.Count >0`:
 - Call `await ProcessExistingResultsAsync(...)`
 - Otherwise:
 - Call `await PerformFullScanAsync(...)`
4. Finalize report (if implementation includes reporting)
5. Restore buttons and enabled state based on directory validity:
 - `SetButtonSoftDisabled(btnScanStart, false)` and `SetButtonSoftDisabled(btnScanReportOnly, false)`
 - `btnScanStart.Enabled = _directoryValid; btnScanReportOnly.Enabled = _directoryValid;`
 - Call `ApplyVisualState(...)` for both
 - Set `_scanRunning = false`

### Full Scan Process (PerformFullScanAsync)
**Parameters:** Service instances + embedArtwork flag

**Process:**
1. Get all .mp3 files in music folder (recursive search)
2. Initialize counters: `processed =0`, `filesNeedingWork =0`
3. For each file:
 - Update progress label: `lblScanProgress.Text = $"Processing: {Path.GetFileName(file)} ({processed +1}/{totalFiles})"`
 - Open file with TagLib# library
 - Check if file has artwork AND all required tags (Artist, Title, Album, AlbumArtist)
 - If complete, skip file and continue
 - Otherwise increment `filesNeedingWork`
 - Extract track info using `ITrackMetadataService.ExtractInfoFromFilename()`
 - If missing artist/title (extraction failed):
 - Add to report as error
 - Call `AddScanLogEntry(filename, "Error", "Error", "N/A", "N/A")`
 - Continue to next file
 - Search for cover art using `IArtworkLookupService.SearchForCoverArtAsync()`
 - If cover not found:
 - Add to report as missing artwork
 - Call `AddScanLogEntry(filename, artist, title, album, "Not found")`
 - Continue to next file
 - If `embedArtwork = true`:
 - Update album tag if missing (use settings default or extracted value)
 - Update track metadata (artist, title, album, albumartist)
 - Download and embed artwork via `IArtworkLookupService.DownloadAndEmbedArtworkAsync()`
 - Call `AddScanLogEntry(filename, artist, title, album, "✓ Embedded")`
 - Else:
 - Call `AddScanLogEntry(filename, artist, title, album, "Available")`
 - Increment `processed` counter
 - Update progress bar: `progressScan.Value = (int)((processed / (double)totalFiles) *100)`
 - Call `Application.DoEvents()` every3 files for UI responsiveness
4. Set progress bar to100%
5. Set final message: `lblScanProgress.Text = $"Found {filesNeedingWork} out of {totalFiles} files missing tags or artwork"`

### Process Existing Results (ProcessExistingResultsAsync)
**Parameters:** Service instances + embedArtwork flag

**Purpose:** Re-process files that were already scanned (report-only mode) to embed artwork

**Process:**
1. Get total rows: `totalRows = gridScanLog.Rows.Count`
2. Initialize counters: `processed =0`, `successCount =0`
3. For each grid row:
 - Get filename from row: `row.Cells["Filename"].Value.ToString()`
 - Update progress label: `lblScanProgress.Text = $"Processing: {filename} ({processed +1}/{totalRows})"`
 - Find full file path by searching music folder tree
 - Get current artwork status: `row.Cells["Artwork"].Value.ToString()`
 - Skip if status is "✓ Processed", starts with "Error:", or "N/A"
 - Extract track info from filename
 - If extraction fails (missing metadata):
 - Call `UpdateScanLogEntry(rowIndex, "N/A")`
 - Continue to next file
 - Check if file already has artwork embedded
 - If artwork missing, search for cover URL
 - If cover not found:
 - Add to report as missing
 - Call `UpdateScanLogEntry(rowIndex, "Not found")`
 - Still proceed to update tags
 - Update album tag if missing
 - Update all track metadata
 - If artwork was missing and URL found:
 - Download and embed it
 - Call `UpdateScanLogEntry(rowIndex, "✓ Processed")`
 - Update all grid columns:
 - `row.Cells["Artist"].Value = artist`
 - `row.Cells["Title"].Value = title`
 - `row.Cells["Album"].Value = album` (via `UpdateScanLogEntryAlbum`)
 - Increment `successCount`
 - Increment `processed`
 - Update progress bar: `progressScan.Value = (int)((processed / (double)totalRows) *100)`
4. Set progress bar to100%
5. Set final message: `lblScanProgress.Text = $"Processed {successCount} out of {totalRows} files to update tags and artwork"`

### Grid Management

#### ConfigureScanGrid
**Called during Form1 constructor:**
1. Clear any existing columns
2. Add columns with data bindings:
 - "Filename" → DataPropertyName: "Filename", FillWeight:30
 - "Artist" → DataPropertyName: "Artist", FillWeight:20
 - "Title" → DataPropertyName: "Title", FillWeight:20
 - "Album" → DataPropertyName: "Album", FillWeight:15
 - "Artwork" → DataPropertyName: "Artwork", FillWeight:15
3. Configure grid properties:
 - `AllowUserToAddRows = false`
 - `AllowUserToDeleteRows = false`
 - `AllowUserToResizeRows = false`
 - `ReadOnly = true`
 - `SelectionMode = FullRowSelect`
 - `MultiSelect = false`
 - `RowHeadersVisible = false`
 - `AutoSizeColumnsMode = Fill`
 - `RowTemplate.Height =32`
4. Apply column header style (grey background, bold text)
5. Apply selection style (blue background when selected)
6. Apply alternating row style (light grey background)
7. Set row height: `gridScanLog.RowTemplate.Height =32`

#### Add Entry (AddScanLogEntry)
**Parameters:** filename, artist, title, album, artworkStatus

**Process:**
1. Add new row to `gridScanLog`:
 - `gridScanLog.Rows.Add(filename, artist, title, album, artworkStatus)`
2. Auto-scroll to latest entry:
 - `gridScanLog.FirstDisplayedScrollingRowIndex = gridScanLog.Rows.Count -1`

#### Find Entry (FindScanLogEntry)
**Parameters:** filename

**Process:**
1. Iterate through all rows in `gridScanLog.Rows`
2. Compare `row.Cells["Filename"].Value.ToString()` with filename
3. Return row index if found, -1 if not found

#### Update Entry (UpdateScanLogEntry)
**Parameters:** rowIndex, newArtworkStatus

**Process:**
1. Update artwork status cell:
 - `gridScanLog.Rows[rowIndex].Cells["Artwork"].Value = newArtworkStatus`
2. Auto-scroll to updated entry:
 - `gridScanLog.FirstDisplayedScrollingRowIndex = rowIndex`

#### Update Album (UpdateScanLogEntryAlbum)
**Parameters:** rowIndex, newAlbum

**Process:**
1. Update album cell:
 - `gridScanLog.Rows[rowIndex].Cells["Album"].Value = newAlbum`

#### Clear Log (ClearScanLog)
**Process:**
1. Remove all rows from grid:
 - `gridScanLog.Rows.Clear()`

### Settings Validation (ValidateSettings)
**Returns:** bool (true if valid, false otherwise)

**Checks:**
1. Music folder is not empty: `!string.IsNullOrWhiteSpace(MusicFolder)`
2. Music folder directory exists: `Directory.Exists(MusicFolder)`
3. Artwork size is between64 and4096: `ArtworkSize >=64 && ArtworkSize <=4096`
4. JPEG quality is between1 and100: `JpegQuality >=1 && JpegQuality <=100`
5. If Spotify enabled (`EnableSpotify = true`):
 - Client ID is not empty: `!string.IsNullOrWhiteSpace(SpotifyClientId)`
 - Client Secret is not empty: `!string.IsNullOrWhiteSpace(SpotifyClientSecret)`
 - Playlist ID is not empty: `!string.IsNullOrWhiteSpace(SpotifyPlaylistId)`

**On failure:**
- Show MessageBox with specific error message
- Return false

### Auto-Save Functionality

#### Pattern TextBox (TxtScanPattern_TextChanged)
**Process:**
1. If `_isBindingSettings = true`, return (skip during initialization)
2. Stop debounce timer: `_patternDebounceTimer.Stop()`
3. Start debounce timer: `_patternDebounceTimer.Start()`

**Timer Tick (after3000ms):**
1. Stop timer: `_patternDebounceTimer.Stop()`
2. If `_isBindingSettings = true`, return
3. Try:
 - Build settings from UI: `var settings = BuildSettingsFromUi()`
 - Persist settings: `PersistSettings(settings)`
4. Catch: Silent fail (auto-save shouldn't interrupt user)

#### Album TextBox (TxtScanAlbum_TextChanged)
**Process:**
1. If `_isBindingSettings = true`, return
2. Stop debounce timer: `_albumDebounceTimer.Stop()`
3. Start debounce timer: `_albumDebounceTimer.Start()`

**Timer Tick (after3000ms):**
1. Stop timer: `_albumDebounceTimer.Stop()`
2. If `_isBindingSettings = true`, return
3. Try:
 - Build settings from UI: `var settings = BuildSettingsFromUi()`
 - Persist settings: `PersistSettings(settings)`
4. Catch: Silent fail

---

## State Management

### Private Fields
- `_directoryValid` (bool): Tracks if music folder is valid
- `_isBindingSettings` (bool): Prevents auto-save during initialization
- `_patternDebounceTimer` (System.Windows.Forms.Timer):3000ms debounce for pattern field
- `_albumDebounceTimer` (System.Windows.Forms.Timer):3000ms debounce for album field
- `_scanRunning` (bool): Guards scan actions and drives soft-disabled visuals during scans

### Settings Binding (BindSettingsToUi)
**Process:**
1. Get settings from DI container: `var s = _services.GetRequiredService<AppSettings>()`
2. Set `_isBindingSettings = true` to prevent auto-save loops
3. Populate all text fields from settings:
 - `txtMusicFolder.Text = s.MusicFolder ?? ""`
 - `txtScanPattern.Text = s.FilenamePattern ?? "%artist% - %title%"`
 - `txtScanAlbum.Text = s.DefaultAlbum ?? ""`
 - `txtSettingsMusicFolder.Text = s.MusicFolder ?? ""` (if exists)
 - Settings screen fields (ClientId, ClientSecret, etc.)
4. Set numeric fields:
 - `numArtworkSize.Value = s.ArtworkSize`
 - `numJpegQuality.Value = s.JpegQuality`
5. Set checkbox:
 - `chkEnableSpotify.Checked = s.EnableSpotify`
6. Set `_isBindingSettings = false`
7. Call `UpdateScanFolderDisplay()`

### Settings Persistence (PersistSettings)
**Parameters:** newSettings (AppSettings)

**Process:**
1. Serialize settings to JSON with indentation:
 - Use `JsonSerializer.Serialize(newSettings, _writeOptions)`
2. Write to disk:
 - Path: `Program.GetSettingsPath()` (typically AppData/Roaming/Artwork/settings.json)
 - Use `File.WriteAllText(path, json)`
3. Update singleton instance in DI container:
 - Get existing settings reference
 - Copy all property values from newSettings to existing instance
 - This ensures all injected references see the updated values

---

## Visual Hierarchy Summary

```
┌───────────────────────────────────────────────────────────────────────────┐
│ panelScan (Panel, Dock: Fill, White, BorderStyle: FixedSingle) │
│ Padding:24px all sides │ Size:1544×1152 │
│ │
│ ┌──────────────────────────────────────────────────────────────────────┐ │
│ │ tableLayoutPanelScanMain (TableLayoutPanel, Size:1496×1064) │ │
│ │5 rows ×1 column │ Margin:0px │ │
│ │ │ │
│ │ ┌────────────────────────────────────────────────────────────────┐ │ │
│ │ │ Row0: tableLayoutPanelScanInputs (AutoSize →144px height) │ │ │
│ │ │ Padding:24px left/top/right,0px bottom │3 rows ×2 cols │ │ │
│ │ │ │ │ │
│ │ │ ┌─────────────────────┬───────────────────────────────────────┐│ │ │
│ │ │ │ lblMusicFolder │ txtMusicFolder ││ │ │
│ │ │ │ "Music folder:" │ ReadOnly, Clickable, Hand cursor ││ │ │
│ │ │ │10pt, Gray (60,60,60│ BorderStyle: FixedSingle,32px height ││ │ │
│ │ │ │ Size:110×28 │ Dock: Fill, Size:1282×32 ││ │ │
│ │ │ │ Margin:0,8,16,8 │ Margin:0,8,0,8 ││ │ │
│ │ │ └─────────────────────┴───────────────────────────────────────┘│ │ │
│ │ │ │ │ │
│ │ │ ┌─────────────────────┬───────────────────────────────────────┐│ │ │
│ │ │ │ lblScanPattern │ txtScanPattern ││ │ │
│ │ │ │ "Filename pattern:" │ Default: "%artist% - %title%" ││ │ │
│ │ │ │10pt, Gray │ Auto-save with3000ms debounce ││ │ │
│ │ │ │ Size:150×28 │32px height, Dock: Fill ││ │ │
│ │ │ │ Margin:0,8,16,8 │ Margin:0,8,0,8 ││ │ │
│ │ │ └─────────────────────┴───────────────────────────────────────┘│ │ │
│ │ │ │ │ │
│ │ │ ┌─────────────────────┬───────────────────────────────────────┐│ │ │
│ │ │ │ lblScanAlbum │ txtScanAlbum ││ │ │
│ │ │ │ "Album name:" │ Auto-save with3000ms debounce ││ │ │
│ │ │ │10pt, Gray │32px height, Dock: Fill ││ │ │
│ │ │ │ Size:118×28 │ Margin:0,8,0,8 ││ │ │
│ │ │ │ Margin:0,8,16,8 │ ││ │ │
│ │ │ └─────────────────────┴───────────────────────────────────────┘│ │ │
│ │ └────────────────────────────────────────────────────────────────┘ │ │
│ │ │ │
│ │ ┌────────────────────────────────────────────────────────────────┐ │ │
│ │ │ Row1: tableLayoutPanelScanButtons (76px absolute height) │ │ │
│ │ │ Margin:0,16,0,0 (16px top) │ Padding:24,0,24,0 │2 cols×1 row│ │ │
│ │ │ │ │ │
│ │ │ ┌──────────────────────────────┬──────────────────────────────┐│ │ │
│ │ │ │ btnScanReportOnly │ btnScanStart ││ │ │
│ │ │ │ "Report Only" │ "Scan + Embed" ││ │ │
│ │ │ │ Blue rgb(33,150,243) │ Purple rgb(103,58,183) ││ │ │
│ │ │ │50% width,9pt Bold │50% width,9pt Bold ││ │ │
│ │ │ │ Rounded:8px, Dock: Fill │ Rounded:8px, Dock: Fill ││ │ │
│ │ │ │ Size:718×60 │ Size:718×60 ││ │ │
│ │ │ │ Margin:0,8,6,8 │ Margin:6,8,0,8 ││ │ │
│ │ │ │ Enabled: _directoryValid │ Enabled: _directoryValid ││ │ │
│ │ │ └──────────────────────────────┴──────────────────────────────┘│ │ │
│ │ │ ↑ │ │ │
│ │ │ └─12px total gap (6px +6px from margins)│ │ │
│ │ └────────────────────────────────────────────────────────────────┘ │ │
│ │ │ │
│ │ ┌────────────────────────────────────────────────────────────────┐ │ │
│ │ │ Row2: lblScanProgress (AutoSize →32px height) │ │ │
│ │ │ Margin:24,16,24,4 │ TextAlign: MiddleLeft │ AutoSize: true │ │ │
│ │ │ │ │ │
│ │ │ States: │ │ │
│ │ │ • Empty initially: "" │ │ │
│ │ │ • During: "Processing: {filename} ({current}/{total})" │ │ │
│ │ │ • After: "Found {count} out of {total} files..." │ │ │
│ │ └────────────────────────────────────────────────────────────────┘ │ │
│ │ │ │
│ │ ┌────────────────────────────────────────────────────────────────┐ │ │
│ │ │ Row3: progressScan (AutoSize →32px height) │ │ │
│ │ │ Margin:24,0,24,0 │ Dock: Fill │ Value:0-100 │ │ │
│ │ │ │ │ │
│ │ │ ▓▓▓▓▓▓▓▓▓▓▓▓▓░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░ (Live updates) │ │ │
││ └────────────────────────────────────────────────────────────────┘ │ │
│ │ │ │
││ ┌────────────────────────────────────────────────────────────────┐ │ │
│ │ │ Row4: gridScanLog (Percent100% → fills remaining720px) │ │ │
│ │ │ Margin:24,16,24,24 │ BorderStyle: FixedSingle │ ReadOnly │ │ │
│ │ │ │ │ │
││ │ ┌──────────┬────────┬────────┬────────┬──────────────────────┐│ │ │
│ │ │ │ Filename │ Artist │ Title │ Album │ Artwork ││ │ │
│ │ │ │ (30%) │ (20%) │ (20%) │ (15%) │ (15%) ││ │ │
│ │ │ ├──────────┼────────┼────────┼────────┼──────────────────────┤│ │ │
│ │ │ │ song.mp3 │ Artist │ Title │ Album │ ✓ Embedded ││ │ │
│ │ │ ├──────────┼────────┼────────┼────────┼──────────────────────┤│ │ │
│ │ │ │ track.mp3 │ Name │ Track │ Name │ Available ││ │ │
│ │ │ ├──────────┼────────┼────────┼────────┼──────────────────────┤│ │ │
│ │ │ │ file.mp3 │ Band │ Song │ Record │ Not found ││ │ │
│ │ │ ├──────────┼────────┼────────┼────────┼──────────────────────┤│ │ │
│ │ │ │ audio.mp3│ Error │ Error │ None │ N/A ││ │ │
│ │ │ └──────────┴────────┴────────┴────────┴──────────────────────┘│ │ │
│ │ │ │ │ │
│ │ │ Row height:32px │ Selection: FullRow (Blue on white/grey) │ │ │
│ │ │ Alternating rows: White / Light Grey rgb(250,250,250) ││ │
│ │ │ Header: Grey rgb(240,240,240), Bold9pt │ │ │
│ │ └────────────────────────────────────────────────────────────────┘ │ │
│ └──────────────────────────────────────────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────────────┘
```

---

## Responsive Behavior

| Screen Width | Input Section | Buttons| Grid Columns |
|----------------|-----------------|----------------------|------------------------------|
| **<800px** | Labels truncate | Stack vertically | Scroll horizontally |
| **800-1200px** | Normal layout | Side by side (50/50) | All visible |
| **>1200px** | Expanded | Side by side (50/50) | All visible with extra space |

---

## Color Reference

| Element | Hex Code | RGB | Purpose |
|-------------------|-----------|----------------------|---------------------------|
| **Primary Blue** | `#2196F3` | `rgb(33,150,243)` | Report Only button, selection |
| **Deep Purple** | `#673AB7` | `rgb(103,58,183)` | Scan + Embed button |
| **Text Gray** | `#3C3C3C` | `rgb(60,60,60)` | Labels, progress text |
| **Border Gray** | `#323232` | `rgb(50,50,50)` | Grid headers |
| **Header Gray** | `#F0F0F0` | `rgb(240,240,240)` | Grid header background |
| **Alt Row Gray** | `#FAFAFA` | `rgb(250,250,250)` | Alternating grid rows |
| **White** | `#FFFFFF` | `rgb(255,255,255)` | Background, grid rows |

### Disabled-state Colors (Derived)
- Background is computed from the button’s base color by blending ~65% toward neutral grey `#D2D2D2`.
- Text is computed by lightening the disabled background by ~20%.
- Hover and Pressed visuals are suppressed by setting `FlatAppearance.MouseOverBackColor` and `MouseDownBackColor` to the disabled background.
- These values are derived in code to match button theme colors automatically.

---

## Implementation Checklist

### Designer File (Form1.Designer.cs)
- [ ] Panel borders configured (sidebar, header, panelScan with FixedSingle)
- [ ] tableLayoutPanelMain margins set to Padding(0) for all content panels
- [ ] tableLayoutPanelScanMain row styles: AutoSize,76px, AutoSize, AutoSize, Percent100%
- [ ] tableLayoutPanelScanInputs padding: Padding(24,24,24,0)
- [ ] tableLayoutPanelScanButtons margin: Padding(0,16,0,0), padding: Padding(24,0,24,0)
- [ ] Button margins: btnScanReportOnly Padding(0,8,6,8), btnScanStart Padding(6,8,0,8)
- [ ] lblScanProgress margin: Padding(24,16,24,4), AutoSize: true
- [ ] progressScan margin: Padding(24,0,24,0)
- [ ] gridScanLog margin: Padding(24,16,24,24)
- [ ] txtMusicFolder: ReadOnly, BorderStyle.FixedSingle, Cursor.Hand, TabIndex0
- [ ] **Form1.Load event wired: `Load += Form1_Load;`** (CRITICAL)

### Code-Behind (Form1.cs)
- [ ] Form1_Load method calls ApplyRoundedCornersToButtons()
- [ ] txtMusicFolder.Click event bound to BtnOpenScanFolder_Click in constructor
- [ ] Debounce timers initialized with3000ms interval
- [ ] Timer tick events wire up auto-save logic
- [ ] TextChanged events bound for pattern and album fields
- [ ] Button click events bound for scan buttons
- [ ] ValidateDirectoryAndUpdateUI enables/disables buttons based on directory validity
- [ ] Soft-disabled visuals used during scans (`SetButtonSoftDisabled` and `_scanRunning` guard)

### Helper Methods (Form1.ButtonHelper.cs)
- [ ] SetRoundedButtonRegion applies8px radius GraphicsPath
- [ ] Resize event subscription maintains rounded corners on size changes
- [ ] ApplyRoundedCornersToButtons calls SetRoundedButtonRegion for all6 buttons

### Grid Configuration (Form1.cs - ConfigureScanGrid)
- [ ]5 columns with correct FillWeight percentages
- [ ] ColumnHeadersDefaultCellStyle with grey background and bold font
- [ ] DefaultCellStyle with blue selection color
- [ ] AlternatingRowsDefaultCellStyle with light grey background
- [ ] RowTemplate.Height set to32px

---

## Known Issues and Considerations

### Border Consistency
The sidebar and header have `BorderStyle.FixedSingle` borders, while content panels (panelScan, panelSettings, panelSpotify) have borders only on panelScan. This creates visual separation between the navigation/header and the main content area.

### Rounded Corners Dependency
Rounded corners on buttons **require** the `Form1_Load` event to be wired in the Designer file. If regenerating the Designer code, ensure `Load += Form1_Load;` is present in the Form1 initialization section.

### Auto-Save Timing
The3-second debounce on pattern and album fields provides a balance between responsiveness and avoiding excessive file I/O. Users must wait3 seconds after stopping typing before changes are persisted.

### Grid Performance
With large music libraries (1000+ files), the grid may experience performance issues. Consider implementing:
- Virtual mode for DataGridView
- Pagination or lazy loading
- Background threading for file operations

### DPI Scaling
All measurements are in pixels at96 DPI (100% scaling). On high-DPI displays, Windows will automatically scale these values, but proportions remain consistent due to the use of TableLayoutPanel with percentage-based columns and AutoSize rows.

---