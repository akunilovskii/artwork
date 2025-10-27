# Scan Screen Layout and Functionality Specification

## Layout Structure

### Overall Container: panelScan
- **Type:** Panel
- **Dock:** Fill
- **BackColor:** White
- **Padding:** 24px all sides (left, top, right, bottom)

### Main Layout: tableLayoutPanelScanMain
- **Type:** TableLayoutPanel
- **Parent:** panelScan
- **Dock:** Fill
- **Rows:** 5
- **Columns:** 1 (full width)
- **Row Styles:**
  1. Row 0: AutoSize (Input fields table)
  2. Row 1: Absolute 60px (Action buttons)
  3. Row 2: Absolute 30px (Progress label)
  4. Row 3: Absolute 30px (Progress bar)
  5. Row 4: Percent 100% (Scan log grid - fills remaining space)

---

## Row 0: Input Fields Section

### Container: tableLayoutPanelScanInputs
- **Type:** TableLayoutPanel
- **Dock:** Top
- **AutoSize:** true
- **Margin:** 0px all sides
- **Padding:** 24px (left, top, right), 0px bottom
- **Columns:** 2
- **Column Styles:**
  - Column 0: AutoSize (labels - width fits longest label text)
  - Column 1: Percent 100% (text fields - stretches to fill)
- **Rows:** 3

#### Row 0 - Music Folder
- **Column 0: lblMusicFolder**
  - Text: "Music folder:"
  - Font: Segoe UI, 10pt
  - ForeColor: rgb(60, 60, 60)
  - AutoSize: true
  - Anchor: MiddleLeft
  - Margin: 0, 8, 16, 8 (right margin creates spacing to text field)
  
- **Column 1: txtMusicFolder**
  - Type: TextBox
  - ReadOnly: true
  - Cursor: Hand (acts as clickable button)
  - BorderStyle: FixedSingle
  - Dock: Fill
  - Font: Segoe UI, 9pt
  - MaximumSize: Height 32px
  - Margin: 0, 8, 0, 8
  - Click Event: Opens folder browser dialog

#### Row 1 - Filename Pattern
- **Column 0: lblScanPattern**
  - Text: "Filename pattern:"
  - Font: Segoe UI, 10pt
  - ForeColor: rgb(60, 60, 60)
  - AutoSize: true
  - Anchor: MiddleLeft
  - Margin: 0, 8, 16, 8
  
- **Column 1: txtScanPattern**
  - Type: TextBox
  - Dock: Fill
  - Font: Segoe UI, 9pt
  - MaximumSize: Height 32px
  - Margin: 0, 8, 0, 8
  - Default Value: "%artist% - %title%"
  - TextChanged Event: Debounced auto-save (3 second delay)

#### Row 2 - Album Name
- **Column 0: lblScanAlbum**
  - Text: "Album name:"
  - Font: Segoe UI, 10pt
  - ForeColor: rgb(60, 60, 60)
  - AutoSize: true
  - Anchor: MiddleLeft
  - Margin: 0, 8, 16, 8
  
- **Column 1: txtScanAlbum**
  - Type: TextBox
  - Dock: Fill
  - Font: Segoe UI, 9pt
  - MaximumSize: Height 32px
  - Margin: 0, 8, 0, 8
  - TextChanged Event: Debounced auto-save (3 second delay)

---

## Row 1: Action Buttons Section

### Container: tableLayoutPanelScanButtons
- **Type:** TableLayoutPanel
- **Dock:** Fill
- **Height:** Absolute 60px
- **Margin:** 24, 16, 24, 0 (same horizontal padding as input section, 16px top spacing)
- **Padding:** 0px
- **Columns:** 2
- **Column Styles:**
  - Column 0: Percent 50%
  - Column 1: Percent 50%
- **Rows:** 1
- **Row Style:** Absolute 60px

#### Column 0: Report Only Button
- **Control:** btnScanReportOnly
- **Text:** "Report Only"
- **Dock:** Fill
- **BackColor:** rgb(33, 150, 243) (ColorPrimaryBlue)
- **ForeColor:** White
- **Font:** Segoe UI, 9pt, Bold
- **FlatStyle:** Flat
- **FlatAppearance.BorderSize:** 0
- **Margin:** 0, 4, 6, 4 (6px right spacing between buttons, 4px vertical padding)
- **Rounded Corners:** 8px radius
- **Click Event:** BtnScanReportOnly_Click (runs scan without embedding artwork)
- **Enabled:** Bound to `_directoryValid` state

#### Column 1: Scan + Embed Button
- **Control:** btnScanStart
- **Text:** "Scan + Embed"
- **Dock:** Fill
- **BackColor:** rgb(103, 58, 183) (ColorDeepPurple)
- **ForeColor:** White
- **Font:** Segoe UI, 9pt, Bold
- **FlatStyle:** Flat
- **FlatAppearance.BorderSize:** 0
- **Margin:** 6, 4, 0, 4 (6px left spacing between buttons, 4px vertical padding)
- **Rounded Corners:** 8px radius
- **Click Event:** BtnScanStart_Click (runs scan and embeds artwork)
- **Enabled:** Bound to `_directoryValid` state

---

## Row 2: Progress Label Section

### Control: lblScanProgress
- **Type:** Label
- **Dock:** Fill
- **Height:** Absolute 30px
- **Margin:** 24, 8, 24, 0 (same horizontal padding, 8px top spacing)
- **Font:** Segoe UI, 9pt
- **ForeColor:** rgb(60, 60, 60)
- **TextAlign:** MiddleLeft
- **Text States:**
  - Initial: "" (empty)
  - During scan: "Processing: {filename} ({current}/{total})"
  - After scan: "Found {count} out of {total} files missing tags or artwork"

---

## Row 3: Progress Bar Section

### Control: progressScan
- **Type:** SegmentedProgressBar (custom control)
- **Dock:** Fill
- **Height:** Absolute 30px
- **Margin:** 24, 8, 24, 0 (same horizontal padding, 8px top spacing)
- **Value Range:** 0-100
- **Behavior:** Updates as percentage of files processed

---

## Row 4: Scan Log Grid Section

### Control: gridScanLog
- **Type:** DataGridView
- **Dock:** Fill
- **Margin:** 24, 8, 24, 24 (same padding, bottom padding matches others)
- **BackgroundColor:** White
- **BorderStyle:** FixedSingle
- **Font:** Segoe UI, 9pt
- **AllowUserToAddRows:** false
- **AllowUserToDeleteRows:** false
- **AllowUserToResizeRows:** false
- **AutoSizeColumnsMode:** Fill
- **MultiSelect:** false
- **RowHeadersVisible:** false
- **SelectionMode:** FullRowSelect
- **RowTemplate.Height:** 32px

### Columns Configuration
1. **Filename** (DataPropertyName: "Filename")
   - FillWeight: 30%
2. **Artist** (DataPropertyName: "Artist")
   - FillWeight: 20%
3. **Title** (DataPropertyName: "Title")
   - FillWeight: 20%
4. **Album** (DataPropertyName: "Album")
   - FillWeight: 15%
5. **Artwork** (DataPropertyName: "Artwork")
   - FillWeight: 15%

### Grid Styling
- **ColumnHeadersDefaultCellStyle:**
  - BackColor: rgb(240, 240, 240)
  - ForeColor: rgb(50, 50, 50)
  - Font: Segoe UI, 9pt, Bold
  - SelectionBackColor: rgb(240, 240, 240)
  
- **DefaultCellStyle:**
  - SelectionBackColor: rgb(33, 150, 243)
  - SelectionForeColor: White
  
- **AlternatingRowsDefaultCellStyle:**
  - BackColor: rgb(250, 250, 250)

---

## Functionality

### Initialization (Form1 Constructor)
1. Call `ConfigureScanGrid()` to set up grid columns and styling
2. Bind `txtMusicFolder.Click` event to `BtnOpenScanFolder_Click`
3. Set `txtMusicFolder.ReadOnly = true`, `BorderStyle = None`, `Cursor = Hand`
4. Initialize debounce timers for pattern and album fields (3000ms interval)
5. Bind `BindSettingsToUi()` to populate initial values
6. Call `UpdateScanFolderDisplay()` to show current music folder path
7. Call `ValidateDirectoryAndUpdateUI()` to enable/disable scan buttons

### Music Folder Selection (BtnOpenScanFolder_Click)
1. Create `FolderBrowserDialog`
2. Set `SelectedPath` to current `txtMusicFolder.Text` if valid
3. Show dialog
4. If user selects folder:
   - Build settings from UI
   - Override MusicFolder with selected path
   - Persist settings
   - Update `txtMusicFolder.Text`
   - Call `ValidateDirectoryAndUpdateUI()`

### Directory Validation (ValidateDirectoryAndUpdateUI)
1. Get current settings from DI container
2. Check if MusicFolder is not empty and directory exists
3. Set `_directoryValid` flag
4. Enable/disable `btnScanStart` and `btnScanReportOnly` based on flag

### Report Only Scan (BtnScanReportOnly_Click)
1. Validate settings (show message if invalid)
2. Call `RunScanAsync(embedArtwork: false)`

### Full Scan + Embed (BtnScanStart_Click)
1. Validate settings (show message if invalid)
2. Call `RunScanAsync(embedArtwork: true)`

### Main Scan Logic (RunScanAsync)
**Parameters:**
- `embedArtwork` (bool): Whether to embed artwork or just report

**Process:**
1. Disable both scan buttons
2. Reset progress bar to 0
3. Clear progress label
4. Check for existing results in grid:
   - If `embedArtwork = true` AND grid has rows: Call `ProcessExistingResultsAsync`
   - Otherwise: Call `PerformFullScanAsync`
5. Finalize report
6. Re-enable scan buttons (if directory valid)

### Full Scan Process (PerformFullScanAsync)
**Parameters:** Same as parent + service instances

**Process:**
1. Get all .mp3 files in music folder (recursive)
2. Initialize counters: processed = 0, filesNeedingWork = 0
3. For each file:
   - Update progress label: "Processing: {filename} ({current}/{total})"
   - Open file with TagLib
   - Check if file has artwork AND all required tags (Artist, Title, Album, AlbumArtist)
   - If complete, skip file
   - Otherwise increment filesNeedingWork
   - Extract track info using `ITrackMetadataService`
   - If missing artist/title:
     - Add to report as error
     - Add to grid with "N/A" artwork status
     - Continue to next file
   - Search for cover art using `IArtworkLookupService`
   - If cover not found:
     - Add to report as missing artwork
     - Add to grid with "Not found" artwork status
     - Continue to next file
   - If `embedArtwork = true`:
     - Update album tag if missing (use settings default)
     - Update track metadata (artist, title, album, albumartist)
     - Download and embed artwork
     - Add to grid with "✓ Embedded" status and updated album
   - Else:
     - Add to grid with "Available" status
   - Update progress bar: (processed / total) * 100
   - Call `Application.DoEvents()` every 3 files for responsiveness
4. Set progress bar to 100%
5. Show final message: "Found {filesNeedingWork} out of {total} files missing tags or artwork"

### Process Existing Results (ProcessExistingResultsAsync)
**Parameters:** Same as parent + service instances

**Purpose:** Re-process files that were already scanned (report-only mode) to embed artwork

**Process:**
1. Get total rows from grid
2. Initialize counters: processed = 0, successCount = 0
3. For each grid row:
   - Get filename from row
   - Update progress label: "Processing: {filename} ({current}/{total})"
   - Find full file path in directory tree
   - Get current artwork status from grid
   - Skip if status is "✓ Processed", starts with "Error:", or "N/A"
   - Extract track info
   - Skip if missing valid metadata (set status to "N/A")
   - Check if file already has artwork embedded
   - If artwork missing, search for cover URL
   - If cover not found:
     - Add to report as missing
     - Set grid status to "Not found"
     - Still update tags even without artwork
     - Increment success counter
     - Continue
   - Update album tag if missing
   - Update all track metadata
   - If artwork was missing and URL found, embed it
   - Update all grid columns (Artist, Title, Album, Artwork)
   - Set artwork status to "✓ Processed"
   - Increment success counter
   - Update progress bar
4. Set progress bar to 100%
5. Show final message: "Processed {successCount} out of {total} files to update tags and artwork"

### Grid Management

#### Add Entry (AddScanLogEntry)
- Add new row with: filename, artist, title, album, artwork status
- Auto-scroll to latest entry

#### Find Entry (FindScanLogEntry)
- Search grid for row with matching filename
- Return row index or -1 if not found

#### Update Entry (UpdateScanLogEntry)
- Update artwork status cell for given row index
- Auto-scroll to updated entry

#### Update Album (UpdateScanLogEntryAlbum)
- Update album cell for given row index

#### Clear Log (ClearScanLog)
- Remove all rows from grid

### Settings Validation (ValidateSettings)
**Checks:**
1. Music folder is not empty and exists
2. Artwork size is between 64 and 4096
3. JPEG quality is between 1 and 100
4. If Spotify enabled:
   - Client ID and Secret are not empty
   - Playlist ID is not empty

### Auto-Save Functionality

#### Pattern TextBox (txtScanPattern.TextChanged)
- Stop and restart 3-second debounce timer
- On timer tick:
  - Stop timer
  - Skip if currently binding settings
  - Build settings from UI
  - Persist settings
  - Silent fail on error

#### Album TextBox (txtScanAlbum.TextChanged)
- Stop and restart 3-second debounce timer
- On timer tick:
  - Stop timer
  - Skip if currently binding settings
  - Build settings from UI
  - Persist settings
  - Silent fail on error

---

## State Management

### Private Fields
- `_directoryValid` (bool): Tracks if music folder is valid
- `_isBindingSettings` (bool): Prevents auto-save during initialization
- `_patternDebounceTimer` (Timer): 3000ms debounce for pattern field
- `_albumDebounceTimer` (Timer): 3000ms debounce for album field

### Settings Binding (BindSettingsToUi)
1. Get settings from DI container
2. Set `_isBindingSettings = true`
3. Populate all text fields from settings
4. Set `_isBindingSettings = false`
5. Call `UpdateScanFolderDisplay()`

### Settings Persistence (PersistSettings)
1. Serialize settings to JSON
2. Write to disk at `Program.GetSettingsPath()`
3. Update singleton instance in DI container with new values

---

## Visual Hierarchy Summary

┌───────────────────────────────────────────────────────────────────────────┐
│ panelScan (Panel, Dock: Fill, BackColor: White, Padding: 24px)            │
│                                                                           │
│  ┌──────────────────────────────────────────────────────────────────────┐ │
│  │ tableLayoutPanelScanMain (TableLayoutPanel, 5 rows × 1 column)       │ │
│  │                                                                      │ │
│  │ ┌────────────────────────────────────────────────────────────────┐   │ │
│  │ │ Row 0: tableLayoutPanelScanInputs (AutoSize, 3 rows × 2 cols)  │   │ │
│  │ │ Padding: 24px left/top/right, 0px bottom                       │   │ │
│  │ │                                                                │   │ │
│  │ │ ┌──────────────────┬─────────────────────────────────────────┐ │   │ │
│  │ │ │ lblMusicFolder   │ txtMusicFolder                          │ │   │ │
│  │ │ │ "Music folder:"  │ (ReadOnly, Clickable, Hand cursor)      │ │   │ │
│  │ │ │ 10pt, Gray       │ BorderStyle: FixedSingle, Height: 32px  │ │   │ │
│  │ │ │ AutoSize width   │ Dock: Fill (100% width)                 │ │   │ │
│  │ │ │ Margin: 0,8,16,8 │ Margin: 0,8,0,8                         │ │   │ │
│  │ │ └──────────────────┴─────────────────────────────────────────┘ │   │ │
│  │ │                                                                │   │ │
│  │ │ ┌──────────────────┬─────────────────────────────────────────┐ │   │ │
│  │ │ │ lblScanPattern   │ txtScanPattern                          │ │   │ │
│  │ │ │ "Filename        │ Default: "%artist% - %title%"           │ │   │ │
│  │ │ │  pattern:"       │ Auto-save with 3s debounce              │ │   │ │
│  │ │ │ 10pt, Gray       │ Height: 32px, Dock: Fill                │ │   │ │
│  │ │ │ Margin: 0,8,16,8 │ Margin: 0,8,0,8                         │ │   │ │
│  │ │ └──────────────────┴─────────────────────────────────────────┘ │   │ │
│  │ │                                                                │   │ │
│  │ │ ┌──────────────────┬─────────────────────────────────────────┐ │   │ │
│  │ │ │ lblScanAlbum     │ txtScanAlbum                            │ │   │ │
│  │ │ │ "Album name:"    │ Auto-save with 3s debounce              │ │   │ │
│  │ │ │ 10pt, Gray       │ Height: 32px, Dock: Fill                │ │   │ │
│  │ │ │ Margin: 0,8,16,8 │ Margin: 0,8,0,8                         │ │   │ │
│  │ │ └──────────────────┴─────────────────────────────────────────┘ │   │ │
│  │ └────────────────────────────────────────────────────────────────┘   │ │
│  │                                                                      │ │
│  │ ┌────────────────────────────────────────────────────────────────┐   │ │
│  │ │ Row 1: tableLayoutPanelScanButtons (Height: 60px)              │   │ │
│  │ │ Margin: 24,16,24,0  │  2 columns × 1 row                       │   │ │
│  │ │                                                                │   │ │
│  │ │ ┌─────────────────────────────┬─────────────────────────────┐  │   │ │
│  │ │ │ btnScanReportOnly           │ btnScanStart                │  │   │ │
│  │ │ │ "Report Only"               │ "Scan + Embed"              │  │   │ │
│  │ │ │ Blue (33,150,243)           │ Purple (103,58,183)         │  │   │ │
│  │ │ │ 50% width, 9pt Bold         │ 50% width, 9pt Bold         │  │   │ │
│  │ │ │ Rounded: 8px, Dock: Fill    │ Rounded: 8px, Dock: Fill    │  │   │ │
│  │ │ │ Margin: 0,4,6,4             │ Margin: 6,4,0,4             │  │   │ │
│  │ │ │ Enabled: _directoryValid    │ Enabled: _directoryValid    │  │   │ │
│  │ │ └─────────────────────────────┴─────────────────────────────┘  │   │ │
│  │ └────────────────────────────────────────────────────────────────┘   │ │
│  │                                                                      │ │
│  │ ┌────────────────────────────────────────────────────────────────┐   │ │
│  │ │ Row 2: lblScanProgress (Height: 30px)                          │   │ │
│  │ │ Margin: 24,8,24,0  │  TextAlign: MiddleLeft                    │   │ │
│  │ │                                                                │   │ │
│  │ │ States:                                                        │   │ │
│  │ │  • Empty initially                                             │   │ │
│  │ │  • "Processing: {filename} ({current}/{total})" during scan    │   │ │
│  │ │  • "Found {count} out of {total} files..." after scan          │   │ │
│  │ └────────────────────────────────────────────────────────────────┘   │ │
│  │                                                                      │ │
│  │ ┌────────────────────────────────────────────────────────────────┐   │ │
│  │ │ Row 3: progressScan (SegmentedProgressBar, Height: 30px)       │   │ │
│  │ │ Margin: 24,8,24,0  │  Value: 0-100, Dock: Fill                 │   │ │
│  │ │                                                                │   │ │
│  │ │ ▓▓▓▓▓▓▓▓▓▓▓▓▓░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░  (Updates live)   │   │ │
│  │ └───────────────────────────────────────────────────────────────-┘   │ │
│  │                                                                      │ │
│  │ ┌────────────────────────────────────────────────────────────────┐   │ │
│  │ │ Row 4: gridScanLog (DataGridView, Fills remaining space)       │   │ │
│  │ │ Margin: 24,8,24,24  │  BorderStyle: FixedSingle                │   │ │
│  │ │                                                                │   │ │
│  │ │ ┌──────────┬────────┬────────┬────────┬──────────────────┐     │   │ │
│  │ │ │ Filename │ Artist │ Title  │ Album  │ Artwork          │     │   │ │
│  │ │ │  (30%)   │ (20%)  │ (20%)  │ (15%)  │ (15%)            │     │   │ │
│  │ │ ├──────────┼────────┼────────┼────────┼──────────────────┤     │   │ │
│  │ │ │ song.mp3 │ Artist │ Title  │ Album  │ ✓ Embedded       │     │   │ │
│  │ │ ├──────────┼────────┼────────┼────────┼──────────────────┤     │   │ │
│  │ │ │ track.mp │ Name   │ Track  │ Name   │ Available        │     │   │ │
│  │ │ ├──────────┼────────┼────────┼────────┼──────────────────┤     │   │ │
│  │ │ │ file.mp3 │ Band   │ Song   │ Record │ Not found        │     │   │ │
│  │ │ ├──────────┼────────┼────────┼────────┼──────────────────┤     │   │ │
│  │ │ │ audio.mp │ Error  │ Error  │ None   │ N/A              │     │   │ │
│  │ │ └──────────┴────────┴────────┴────────┴──────────────────┘     │   │ │
│  │ │                                                                │   │ │
│  │ │ Row height: 32px  │  Selection: FullRow (Blue background)      │   │ │
│  │ │ Alternating rows: White/Light Gray (250,250,250)               │   │ │
│  │ │ Header: Gray (240,240,240), Bold 9pt                           │   │ │
│  │ └────────────────────────────────────────────────────────────────┘   │ │
│  └──────────────────────────────────────────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────────────┘

### Layout Flow Diagram
graph TD A["panelScan<br/>(Panel, Fill, White, 24px padding)"] --> B["tableLayoutPanelScanMain<br/>(TableLayoutPanel, 5 rows)"]
B --> C["Row 0: tableLayoutPanelScanInputs<br/>(AutoSize, 3×2 grid)"]
B --> D["Row 1: tableLayoutPanelScanButtons<br/>(60px height, 2×1 grid)"]
B --> E["Row 2: lblScanProgress<br/>(30px label)"]
B --> F["Row 3: progressScan<br/>(30px progress bar)"]
B --> G["Row 4: gridScanLog<br/>(Fill remaining, DataGridView)"]

C --> C1["lblMusicFolder<br/>txtMusicFolder"]
C --> C2["lblScanPattern<br/>txtScanPattern"]
C --> C3["lblScanAlbum<br/>txtScanAlbum"]

D --> D1["btnScanReportOnly<br/>(Blue, 50%)"]
D --> D2["btnScanStart<br/>(Purple, 50%)"]

G --> G1["Filename (30%)"]
G --> G2["Artist (20%)"]
G --> G3["Title (20%)"]
G --> G4["Album (15%)"]
G --> G5["Artwork (15%)"]

style A fill:#ffffff,stroke:#333,stroke-width:2px
style B fill:#f0f0f0,stroke:#333,stroke-width:1px
style C fill:#e3f2fd,stroke:#2196F3,stroke-width:1px
style D fill:#f3e5f5,stroke:#9c27b0,stroke-width:1px
style E fill:#fff3e0,stroke:#ff9800,stroke-width:1px
style F fill:#e8f5e9,stroke:#4caf50,stroke-width:1px
style G fill:#fce4ec,stroke:#e91e63,stroke-width:1px


### Responsive Behavior

| Screen Width   | Input Section   | Buttons              | Grid Columns                 |
|----------------|-----------------|----------------------|------------------------------|
| **< 800px**    | Labels truncate | Stack vertically     | Scroll horizontally          |
| **800-1200px** | Normal layout   | Side by side (50/50) | All visible                  |
| **> 1200px**   | Expanded        | Side by side (50/50) | All visible with extra space |

### Color Reference

| Element          |Color Code | RGB                  | Purpose                |
|------------------|-----------|----------------------|------------------------|
| **Primary Blue** | `#2196F3` | `rgb(33, 150, 243)`  | Report Only button     |
| **Deep Purple**  | `#673AB7` | `rgb(103, 58, 183)`  | Scan + Embed button    |
| **Text Gray**    | `#3C3C3C` | `rgb(60, 60, 60)`    | Labels and text        |
| **Border Gray**  | `#323232` | `rgb(50, 50, 50)`    | Grid headers           |
| **Light Gray**   | `#F0F0F0` | `rgb(240, 240, 240)` | Grid header background |
| **Alt Row Gray** | `#FAFAFA` | `rgb(250, 250, 250)` | Alternating grid rows  |

---