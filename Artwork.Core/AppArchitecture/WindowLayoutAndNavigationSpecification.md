# Application Window Layout and Navigation Specification

## Overall Application Structure

### Main Window: Form1
- **Type:** Form
- **Text:** "Artwork Scanner"
- **ClientSize:** Size(1950, 1280)
- **AutoScaleMode:** AutoScaleMode.Font
- **AutoScaleDimensions:** SizeF(13F, 32F)
- **Icon:** app.ico (from embedded resources)
- **StartPosition:** CenterScreen (recommended)
- **MinimumSize:** Size(1200, 800) (recommended)
- **BackColor:** Color.White

### Root Container: content
- **Type:** Panel
- **Dock:** DockStyle.Fill
- **Location:** Point(0, 0)
- **Size:** Size(1950, 1280)
- **Margin:** Padding(5, 5, 5, 5)
- **BackColor:** Color.White
- **Child Controls:** tableLayoutPanelMain

---

## Main Layout Structure: tableLayoutPanelMain

### Layout Configuration
- **Type:** TableLayoutPanel
- **Parent:** content
- **Dock:** DockStyle.Fill
- **Location:** Point(0, 0)
- **Size:** Size(1950, 1280)
- **Margin:** Padding(0)
- **ColumnCount:** 1
- **RowCount:** 2

### Column Styles
- **Column 0:** SizeType.Percent, 100F (full width)

### Row Styles
1. **Row 0 (Navigation Header):** SizeType.Absolute, 100F (100px fixed height)
2. **Row 1 (Content Area):** SizeType.Percent, 100F (fills remaining height)

### Layout Cell Assignments
- **Cell [0, 0]:** header (navigation panel)
- **Cell [0, 1]:** panelScan, panelSpotify, panelSettings (stacked, only one visible at a time)

---

## Navigation Header Section (Row 0)

### Container: header
- **Type:** Panel
- **Dock:** DockStyle.Fill
- **Location:** Point(0, 0)
- **Size:** Size(1950, 100)
- **Margin:** Padding(0)
- **BackColor:** Color.White
- **BorderStyle:** BorderStyle.None (clean, borderless header)
- **TabIndex:** 1

### Navigation Tabs Structure

The header contains three clickable navigation panels arranged horizontally. The panels are added in **reverse visual order** due to `Dock.Left` stacking behavior:

**Add Order (in Designer):**
```csharp
header.Controls.Add(headerSettings);  // Added first ? appears right (Dock.Fill)
header.Controls.Add(headerSpotify);   // Added second ? appears middle (Dock.Left)
header.Controls.Add(headerScan);      // Added last ? appears left (Dock.Left)
```

**Visual Order (left to right):**
1. Scan (leftmost)
2. Spotify (middle)
3. Settings (rightmost)

---

### Tab 1: Scan Navigation Panel

#### Container: headerScan
- **Type:** Panel
- **Dock:** DockStyle.Left
- **Location:** Point(0, 0)
- **Size:** Size(650, 100)
- **Margin:** Padding(0)
- **BorderStyle:** BorderStyle.FixedSingle (creates visible separator)
- **Cursor:** Cursors.Hand
- **TabIndex:** 0

**Active State:**
- **BackColor:** Color.FromArgb(0, 122, 204) (Primary Blue #007ACC)
- **Label Font:** Segoe UI, 14pt, FontStyle.Bold
- **Label ForeColor:** Color.White

**Inactive State:**
- **BackColor:** Color.FromArgb(240, 240, 240) (Light Gray #F0F0F0)
- **Label Font:** Segoe UI, 14pt, FontStyle.Regular
- **Label ForeColor:** Color.FromArgb(60, 60, 60) (Dark Gray #3C3C3C)

#### Label: lblHeaderScan
- **Type:** Label
- **Parent:** headerScan
- **Dock:** DockStyle.Fill
- **Location:** Point(0, 0)
- **Size:** Size(648, 98) (accounts for 2px border)
- **Text:** "Scan"
- **TextAlign:** ContentAlignment.MiddleCenter
- **TabIndex:** 0
- **Font:** Segoe UI, 14pt (Bold when active, Regular when inactive)
- **ForeColor:** Color.White (active) or Color.FromArgb(60, 60, 60) (inactive)

**Interaction:**
- **Click Events:** Both headerScan.Click and lblHeaderScan.Click trigger `NavigateToView("Scan")`
- **Cursor:** Inherited from parent (Cursors.Hand)

---

### Tab 2: Spotify Navigation Panel

#### Container: headerSpotify
- **Type:** Panel
- **Dock:** DockStyle.Left
- **Location:** Point(650, 0)
- **Size:** Size(650, 100)
- **Margin:** Padding(0)
- **BorderStyle:** BorderStyle.FixedSingle
- **Cursor:** Cursors.Hand
- **TabIndex:** 1

**Active State:**
- **BackColor:** Color.FromArgb(0, 122, 204) (Primary Blue #007ACC)
- **Label Font:** Segoe UI, 14pt, FontStyle.Bold
- **Label ForeColor:** Color.White

**Inactive State:**
- **BackColor:** Color.FromArgb(240, 240, 240) (Light Gray #F0F0F0)
- **Label Font:** Segoe UI, 14pt, FontStyle.Regular
- **Label ForeColor:** Color.FromArgb(60, 60, 60) (Dark Gray #3C3C3C)

#### Label: lblHeaderSpotify
- **Type:** Label
- **Parent:** headerSpotify
- **Dock:** DockStyle.Fill
- **Location:** Point(0, 0)
- **Size:** Size(648, 98)
- **Text:** "Spotify"
- **TextAlign:** ContentAlignment.MiddleCenter
- **TabIndex:** 0
- **Font:** Segoe UI, 14pt (Bold when active, Regular when inactive)
- **ForeColor:** Color.White (active) or Color.FromArgb(60, 60, 60) (inactive)

**Interaction:**
- **Click Events:** Both headerSpotify.Click and lblHeaderSpotify.Click trigger `NavigateToView("Spotify")`
- **Cursor:** Inherited from parent (Cursors.Hand)

---

### Tab 3: Settings Navigation Panel

#### Container: headerSettings
- **Type:** Panel
- **Dock:** DockStyle.Fill (fills remaining horizontal space)
- **Location:** Point(1300, 0)
- **Size:** Size(650, 100) (approximate, stretches to fill)
- **Margin:** Padding(0)
- **BorderStyle:** BorderStyle.FixedSingle
- **Cursor:** Cursors.Hand
- **TabIndex:** 2

**Active State:**
- **BackColor:** Color.FromArgb(0, 122, 204) (Primary Blue #007ACC)
- **Label Font:** Segoe UI, 14pt, FontStyle.Bold
- **Label ForeColor:** Color.White

**Inactive State:**
- **BackColor:** Color.FromArgb(240, 240, 240) (Light Gray #F0F0F0)
- **Label Font:** Segoe UI, 14pt, FontStyle.Regular
- **Label ForeColor:** Color.FromArgb(60, 60, 60) (Dark Gray #3C3C3C)

#### Label: lblHeaderSettings
- **Type:** Label
- **Parent:** headerSettings
- **Dock:** DockStyle.Fill
- **Location:** Point(0, 0)
- **Size:** Size(648, 98)
- **Text:** "Settings"
- **TextAlign:** ContentAlignment.MiddleCenter
- **TabIndex:** 0
- **Font:** Segoe UI, 14pt (Bold when active, Regular when inactive)
- **ForeColor:** Color.White (active) or Color.FromArgb(60, 60, 60) (inactive)

**Interaction:**
- **Click Events:** Both headerSettings.Click and lblHeaderSettings.Click trigger `NavigateToView("Settings")`
- **Cursor:** Inherited from parent (Cursors.Hand)

---

## Content Area Section (Row 1)

### Content Panel Architecture

All three content panels occupy the same position in the layout and are toggled visible/invisible based on navigation selection. Only one panel is visible at any time.

**Shared Properties (All Content Panels):**
- **Dock:** DockStyle.Fill
- **Location:** Point(0, 100) (below header)
- **Size:** Size(1950, 1180) (full width, fills remaining height)
- **Margin:** Padding(0)
- **BackColor:** Color.White
- **BorderStyle:** BorderStyle.FixedSingle (creates consistent border on content)
- **Padding:** Padding(24) (24px spacing inside all panels)

---

### Content Panel 1: Scan Screen

#### Container: panelScan
- **Type:** Panel
- **Visible:** true (default, initial view)
- **TabIndex:** 2
- **All shared properties from above**

**Contents:**
Detailed in **ScanScreenSpecification.md**
- tableLayoutPanelScanMain (5 rows ? 1 column)
- Input fields section (music folder, pattern, album)
- Action buttons (Report Only, Scan + Embed)
- Progress label and bar
- Scan log data grid

---

### Content Panel 2: Spotify Screen

#### Container: panelSpotify
- **Type:** Panel
- **Visible:** false (hidden by default)
- **TabIndex:** 0
- **All shared properties from above**

#### Main Layout: spotifyMainLayout (created dynamically in BuildSpotifyUI)
- **Type:** TableLayoutPanel
- **Parent:** panelSpotify
- **Dock:** DockStyle.Fill
- **Location:** Point(0, 0)
- **Size:** Fills panelSpotify (1902 ? 1132 after padding)
- **Margin:** Padding(0)
- **Padding:** Padding(24) (internal spacing matching panelScan)
- **ColumnCount:** 1
- **RowCount:** 6

#### Column Styles
- **Column 0:** SizeType.Percent, 100F (full width)

#### Row Styles
1. **Row 0:** SizeType.AutoSize (Info label)
2. **Row 1:** SizeType.AutoSize (Playlist selection row)
3. **Row 2:** SizeType.AutoSize (Progress bar, 39px height)
4. **Row 3:** SizeType.Absolute, 76F (Button container)
5. **Row 4:** SizeType.AutoSize (Select All checkbox)
6. **Row 5:** SizeType.Percent, 100F (Grid - fills remaining space)

---

##### Row 0: Info Label

**Control: lblSpotifyInfo**
- **Type:** Label
- **Dock:** DockStyle.Top
- **AutoSize:** true
- **Font:** Segoe UI, 10pt Regular
- **ForeColor:** Color.FromArgb(60, 60, 60) (Dark Gray)
- **Margin:** Padding(0, 0, 0, 16) (16px bottom spacing)
- **Padding:** Padding(0)
- **Text:** "Discover candidates, then add selected to playlist."
- **TabIndex:** 0

---

##### Row 1: Playlist Selection

**Container: playlistLayout (nested TableLayoutPanel)**
- **Type:** TableLayoutPanel
- **Dock:** DockStyle.Top
- **AutoSize:** true
- **ColumnCount:** 2
- **RowCount:** 1
- **Margin:** Padding(0, 0, 0, 16) (16px bottom spacing)
- **Padding:** Padding(0)

**Column Styles:**
- **Column 0:** SizeType.AutoSize (label)
- **Column 1:** SizeType.Percent, 100F (combobox stretches)

**Row Style:**
- **Row 0:** SizeType.AutoSize

###### Column 0: Playlist Label
**Control: lblSpotifyPlaylist**
- **Type:** Label
- **AutoSize:** true
- **Anchor:** AnchorStyles.Left (vertically centered)
- **Font:** Segoe UI, 10pt Regular
- **ForeColor:** Color.FromArgb(60, 60, 60)
- **Margin:** Padding(0, 0, 16, 0) (16px right spacing)
- **Text:** "Target playlist:"
- **TabIndex:** 1

###### Column 1: Playlist ComboBox
**Control: cmbSpotifyPlaylist**
- **Type:** ComboBox
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **DropDownStyle:** ComboBoxStyle.DropDownList (read-only dropdown)
- **Margin:** Padding(0)
- **MaximumSize:** Size(500, 0) (caps width at 500px but fills if less space)
- **TabIndex:** 2
- **Initial Value:** "Loading playlists..." (populated by LoadSpotifyPlaylistsAsync)
- **SelectedIndexChanged Event:** CmbSpotifyPlaylist_SelectedIndexChanged

---

##### Row 2: Progress Bar

**Control: progressSpotify**
- **Type:** SegmentedProgressBar (custom control)
- **Dock:** DockStyle.Top
- **Height:** 39px
- **Margin:** Padding(0, 0, 0, 16) (16px bottom spacing)
- **TabIndex:** 3
- **Value Range:** 0-100 (percentage)

---

##### Row 3: Action Buttons

**Container: buttonLayout (nested TableLayoutPanel)**
- **Type:** TableLayoutPanel
- **Dock:** DockStyle.Fill
- **Height:** 76px
- **ColumnCount:** 2
- **RowCount:** 1
- **Margin:** Padding(0, 0, 0, 16) (16px bottom spacing)
- **Padding:** Padding(0)

**Column Styles:**
- **Column 0:** SizeType.Percent, 50F
- **Column 1:** SizeType.Percent, 50F

**Row Style:**
- **Row 0:** SizeType.Percent, 100F

###### Column 0: Discover Button
**Control: btnSpotifyDiscover**
- **Text:** "Discover"
- **Dock:** DockStyle.Fill
- **BackColor:** Color.FromArgb(103, 58, 183) (Deep Purple #673AB7)
- **ForeColor:** Color.White
- **Font:** Segoe UI, 9pt, FontStyle.Bold
- **FlatStyle:** FlatStyle.Flat
- **FlatAppearance.BorderSize:** 0
- **Margin:** Padding(0, 4, 3, 4) (left button spacing)
- **Rounded Corners:** 8px radius (via SetRoundedButtonRegion)
- **Click Event:** BtnSpotifyDiscover_Click

###### Column 1: Add Selected Button
**Control: btnSpotifyAddSelected**
- **Text:** "Add selected"
- **Dock:** DockStyle.Fill
- **BackColor:** Color.FromArgb(33, 150, 243) (Primary Blue #2196F3)
- **ForeColor:** Color.White
- **Font:** Segoe UI, 9pt, FontStyle.Bold
- **FlatStyle:** FlatStyle.Flat
- **FlatAppearance.BorderSize:** 0
- **Margin:** Padding(3, 4, 0, 4) (right button spacing)
- **Rounded Corners:** 8px radius (via SetRoundedButtonRegion)
- **Click Event:** BtnSpotifyAddSelected_Click

**Button Gap:** 6px total (3px + 3px from margins)

---

##### Row 4: Select All Checkbox

**Control: chkSelectAll**
- **Type:** CheckBox
- **Dock:** DockStyle.Top
- **AutoSize:** true
- **Font:** Segoe UI, 10pt Regular
- **ForeColor:** Color.FromArgb(60, 60, 60)
- **Margin:** Padding(0, 0, 0, 8) (8px bottom spacing)
- **Text:** "Select All"
- **TabIndex:** 4

---

##### Row 5: Discovery Grid

**Control: gridSpotify**
- **Type:** DataGridView
- **Dock:** DockStyle.Fill
- **Margin:** Padding(0)
- **BackgroundColor:** Color.White
- **BorderStyle:** BorderStyle.FixedSingle
- **Font:** Segoe UI, 9pt Regular
- **AllowUserToAddRows:** false
- **AllowUserToDeleteRows:** false
- **AllowUserToResizeRows:** false
- **AutoSizeColumnsMode:** DataGridViewAutoSizeColumnsMode.Fill
- **MultiSelect:** false
- **ReadOnly:** true
- **RowHeadersVisible:** false
- **SelectionMode:** DataGridViewSelectionMode.FullRowSelect
- **ColumnHeadersHeight:** 46px
- **TabIndex:** 5

**Columns Configuration:**
1. **Select** (DataPropertyName: "Selected")
   - CheckBox column
   - Width: 50px fixed
2. **Artist** (DataPropertyName: "Artist")
   - FillWeight: 25%
3. **Title** (DataPropertyName: "Title")
   - FillWeight: 25%
4. **Album** (DataPropertyName: "Album")
   - FillWeight: 25%
5. **Status** (DataPropertyName: "Status")
   - FillWeight: 25%
   - Displays: "Found", "Not found", "Added", "Error"

**Grid Styling:**
- **ColumnHeadersDefaultCellStyle:**
  - BackColor: rgb(240, 240, 240)
  - ForeColor: rgb(50, 50, 50)
  - Font: Segoe UI, 9pt, Bold
  
- **DefaultCellStyle:**
  - SelectionBackColor: rgb(33, 150, 243)
  - SelectionForeColor: Color.White
  
- **AlternatingRowsDefaultCellStyle:**
  - BackColor: rgb(250, 250, 250)

---

### Content Panel 3: Settings Screen

#### Container: panelSettings
- **Type:** Panel
- **Visible:** false (hidden by default)
- **AutoScroll:** true (enables vertical scrolling)
- **TabIndex:** 4
- **All shared properties from above**

#### Scroll Container: settingsScrollPanel
- **Type:** Panel
- **Parent:** panelSettings
- **Dock:** DockStyle.Fill
- **Location:** Point(24, 24) (accounts for parent padding)
- **Size:** Size(1902, 1132) (parent size minus padding)
- **Margin:** Padding(0)
- **BackColor:** Color.White
- **AutoScroll:** true
- **TabIndex:** 0

#### Main Layout: tableSettings (created dynamically in BuildHardcodedSettingsUI)
- **Type:** TableLayoutPanel
- **Parent:** settingsScrollPanel
- **Dock:** DockStyle.Top
- **AutoSize:** true
- **AutoSizeMode:** AutoSizeMode.GrowAndShrink
- **ColumnCount:** 2
- **RowCount:** Dynamic (AddRows growth style)
- **Padding:** Padding(16)
- **Margin:** Padding(0)
- **GrowStyle:** TableLayoutPanelGrowStyle.AddRows

#### Column Styles
- **Column 0:** SizeType.Percent, 20F (labels - 20% width)
- **Column 1:** SizeType.Percent, 80F (controls - 80% width)

#### Rows (Dynamic, built in code)

##### Section 1: General Settings

###### Row 0: Section Header
**Control: lblSettingsHeader**
- **Type:** Label
- **Text:** "General Settings:"
- **Font:** Segoe UI, 11pt, FontStyle.Bold
- **ForeColor:** Color.FromArgb(33, 33, 33)
- **AutoSize:** true
- **Anchor:** AnchorStyles.Left | AnchorStyles.Top
- **Margin:** Padding(0, 0, 0, 24) (24px bottom spacing)
- **ColumnSpan:** 2 (spans both columns)

###### Row 1: Music Folder
**Column 0: Label**
- **Type:** Label
- **Text:** "Music Folder:"
- **Font:** Segoe UI, 10pt Regular
- **ForeColor:** Color.FromArgb(60, 60, 60)
- **AutoSize:** true
- **Anchor:** AnchorStyles.Left | AnchorStyles.Top
- **Margin:** Padding(0, 8, 8, 4)

**Column 1: TextBox (txtSettingsMusicFolder)**
- **Type:** TextBox
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **ReadOnly:** true
- **BorderStyle:** BorderStyle.FixedSingle
- **Cursor:** Cursors.Hand
- **Margin:** Padding(8, 4, 0, 4)
- **MaximumSize:** Size.Empty (fills available width)
- **Click Event:** BtnOpenScanFolder_Click (opens folder browser)

###### Row 2: Artwork Size
**Column 0: Label**
- **Type:** Label
- **Text:** "Artwork Size:"
- **Font:** Segoe UI, 10pt Regular
- **AutoSize:** true
- **Margin:** Padding(0, 8, 8, 4)

**Column 1: NumericUpDown (numArtworkSize)**
- **Type:** NumericUpDown
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **Minimum:** 64
- **Maximum:** 4096
- **Value:** 1200 (default)
- **Increment:** 100
- **Margin:** Padding(8, 4, 0, 4)
- **MaximumSize:** Size.Empty

###### Row 3: JPEG Quality
**Column 0: Label**
- **Type:** Label
- **Text:** "JPEG Quality:"
- **Font:** Segoe UI, 10pt Regular
- **AutoSize:** true
- **Margin:** Padding(0, 8, 8, 4)

**Column 1: NumericUpDown (numJpegQuality)**
- **Type:** NumericUpDown
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **Minimum:** 10
- **Maximum:** 100
- **Value:** 90 (default)
- **Increment:** 5
- **Margin:** Padding(8, 4, 0, 4)
- **MaximumSize:** Size.Empty

##### Section 2: Spotify Settings

###### Row 4: Section Header
**Control: lblSpotifyHeader**
- **Type:** Label
- **Text:** "Spotify Settings:"
- **Font:** Segoe UI, 11pt, FontStyle.Bold
- **AutoSize:** true
- **Anchor:** AnchorStyles.Left | AnchorStyles.Top
- **Margin:** Padding(0, 40, 0, 24) (40px top, 24px bottom spacing)
- **ColumnSpan:** 2

###### Row 5: Enable Spotify Checkbox
**Column 0: Empty**

**Column 1: CheckBox (chkEnableSpotify)**
- **Type:** CheckBox
- **Text:** "Enable Spotify Sync"
- **Font:** Segoe UI, 10pt Regular
- **ForeColor:** Color.FromArgb(60, 60, 60)
- **AutoSize:** true
- **Dock:** DockStyle.Left
- **Margin:** Padding(8, 4, 0, 4)

###### Row 6: Client ID
**Column 0: Label**
- **Type:** Label
- **Text:** "Client ID:"
- **Font:** Segoe UI, 10pt Regular
- **AutoSize:** true
- **Margin:** Padding(0, 8, 8, 4)

**Column 1: TextBox (txtSpotifyClientId)**
- **Type:** TextBox
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **Margin:** Padding(8, 4, 0, 4)
- **MaximumSize:** Size.Empty
- **PasswordChar:** None

###### Row 7: Client Secret
**Column 0: Label**
- **Type:** Label
- **Text:** "Client Secret:"
- **Font:** Segoe UI, 10pt Regular
- **AutoSize:** true
- **Margin:** Padding(0, 8, 8, 4)

**Column 1: TextBox (txtSpotifyClientSecret)**
- **Type:** TextBox
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **Margin:** Padding(8, 4, 0, 4)
- **MaximumSize:** Size.Empty
- **PasswordChar:** '?' (recommended for security)

###### Row 8: Refresh Token
**Column 0: Label**
- **Type:** Label
- **Text:** "Refresh Token:"
- **Font:** Segoe UI, 10pt Regular
- **AutoSize:** true
- **Margin:** Padding(0, 8, 8, 4)

**Column 1: TextBox (txtSpotifyRefreshToken)**
- **Type:** TextBox
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **Margin:** Padding(8, 4, 0, 4)
- **MaximumSize:** Size.Empty
- **PasswordChar:** '?' (recommended)

###### Row 9: Playlist ID
**Column 0: Label**
- **Type:** Label
- **Text:** "Playlist ID:"
- **Font:** Segoe UI, 10pt Regular
- **AutoSize:** true
- **Margin:** Padding(0, 8, 8, 4)

**Column 1: TextBox (txtSpotifyPlaylistId)**
- **Type:** TextBox
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **Margin:** Padding(8, 4, 0, 4)
- **MaximumSize:** Size.Empty

###### Row 10: Redirect URI
**Column 0: Label**
- **Type:** Label
- **Text:** "Redirect URI:"
- **Font:** Segoe UI, 10pt Regular
- **AutoSize:** true
- **Margin:** Padding(0, 8, 8, 4)

**Column 1: TextBox (txtSpotifyRedirectUri)**
- **Type:** TextBox
- **Dock:** DockStyle.Fill
- **Font:** Segoe UI, 9pt Regular
- **Margin:** Padding(8, 4, 0, 4)
- **MaximumSize:** Size.Empty
- **Text:** "http://localhost:5000/callback" (default)

##### Section 3: Action Buttons

###### Row 11: Button Container
**Column 0: Empty**

**Column 1: tableLayoutPanelSettingsButtons (nested TableLayoutPanel)**
- **Type:** TableLayoutPanel
- **Dock:** DockStyle.Top
- **Height:** 76px
- **ColumnCount:** 2
- **RowCount:** 1
- **Margin:** Padding(8, 24, 0, 4) (24px top spacing)
- **Padding:** Padding(0)

**Column Styles:**
- **Column 0:** SizeType.Percent, 50F
- **Column 1:** SizeType.Percent, 50F

**Row Style:**
- **Row 0:** SizeType.Absolute, 60F

**Column 0: Save Settings Button (btnSaveSettings)**
- **Text:** "Save"
- **Dock:** DockStyle.Fill
- **BackColor:** Color.FromArgb(33, 150, 243) (Primary Blue)
- **ForeColor:** Color.White
- **Font:** Segoe UI, 9pt, FontStyle.Bold
- **FlatStyle:** FlatStyle.Flat
- **FlatAppearance.BorderSize:** 0
- **Margin:** Padding(0, 4, 3, 4) (left button spacing)
- **Rounded Corners:** 8px radius
- **Click Event:** BtnSaveSettings_Click

**Column 1: Test Spotify Button (btnTestSpotify)**
- **Text:** "Test Spotify Auth"
- **Dock:** DockStyle.Fill
- **BackColor:** Color.FromArgb(76, 175, 80) (Success Green #4CAF50)
- **ForeColor:** Color.White
- **Font:** Segoe UI, 9pt, FontStyle.Bold
- **FlatStyle:** FlatStyle.Flat
- **FlatAppearance.BorderSize:** 0
- **Margin:** Padding(3, 4, 0, 4) (right button spacing)
- **Rounded Corners:** 8px radius
- **Click Event:** BtnTestSpotify_Click

---

## Navigation Logic and State Management

### Navigation State Tracking

#### Private Field: currentSelectedPanel
- **Type:** Panel?
- **Purpose:** Tracks the currently active navigation tab panel
- **Initial Value:** null
- **Set During:** InitializeNavButtons() to headerScan

### Navigation Methods (Form1.Navigation.cs)

#### InitializeNavButtons()
**Called During:** Form1 constructor, after InitializeComponent()

**Process:**
1. Wire up click events for all navigation panels and labels:
   ```csharp
   headerScan.Click += (s, e) => NavigateToView("Scan");
   lblHeaderScan.Click += (s, e) => NavigateToView("Scan");
   
   headerSpotify.Click += (s, e) => NavigateToView("Spotify");
   lblHeaderSpotify.Click += (s, e) => NavigateToView("Spotify");
   
   headerSettings.Click += (s, e) => NavigateToView("Settings");
   lblHeaderSettings.Click += (s, e) => NavigateToView("Settings");
   ```

2. Set initial active state:
   ```csharp
   currentSelectedPanel = headerScan;
   SetPanelSelectedState(headerScan, lblHeaderScan);
   ```

---

#### NavigateToView(string view)
**Parameters:** view - "Scan", "Spotify", or "Settings"

**Process:**
1. Call `ResetHeaderStates()` to clear all tab states
2. Switch on view parameter:
   - **"Scan":**
     - Set `currentSelectedPanel = headerScan`
     - Call `SetPanelSelectedState(headerScan, lblHeaderScan)`
   - **"Spotify":**
     - Set `currentSelectedPanel = headerSpotify`
     - Call `SetPanelSelectedState(headerSpotify, lblHeaderSpotify)`
   - **"Settings":**
     - Set `currentSelectedPanel = headerSettings`
     - Call `SetPanelSelectedState(headerSettings, lblHeaderSettings)`
3. Call `ShowView(view)` to toggle content panel visibility

---

#### ResetHeaderStates()
**Purpose:** Reset all navigation tabs to inactive state

**Process:**
1. Reset Scan tab:
   ```csharp
   headerScan.BackColor = Color.FromArgb(240, 240, 240);
   lblHeaderScan.ForeColor = Color.FromArgb(60, 60, 60);
   lblHeaderScan.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
   ```

2. Reset Spotify tab:
   ```csharp
   headerSpotify.BackColor = Color.FromArgb(240, 240, 240);
   lblHeaderSpotify.ForeColor = Color.FromArgb(60, 60, 60);
   lblHeaderSpotify.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
   ```

3. Reset Settings tab:
   ```csharp
   headerSettings.BackColor = Color.FromArgb(240, 240, 240);
   lblHeaderSettings.ForeColor = Color.FromArgb(60, 60, 60);
   lblHeaderSettings.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
   ```

---

#### SetPanelSelectedState(Panel panel, Label label)
**Parameters:**
- panel - The navigation panel to activate
- label - The label within the panel

**Process:**
1. Set active background color:
   ```csharp
   panel.BackColor = Color.FromArgb(0, 122, 204); // Primary Blue
   ```

2. Set active label styling:
   ```csharp
   label.ForeColor = Color.White;
   label.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
   ```

---

#### ShowView(string view)
**Parameters:** view - "Scan", "Spotify", or "Settings"

**Purpose:** Toggle content panel visibility

**Process:**
1. Set each panel's Visible property:
   ```csharp
   panelScan.Visible = view == "Scan";
   panelSpotify.Visible = view == "Spotify";
   panelSettings.Visible = view == "Settings";
   ```

**Result:** Only one content panel is visible at a time, all others are hidden.

---

## Visual Layout Hierarchy

```
Form1 (1950?1280)
??? content (Panel, Dock: Fill)
    ??? tableLayoutPanelMain (TableLayoutPanel, 1 column ? 2 rows)
        ??? Row 0 (100px absolute): header (Panel, no border)
        ?   ??? headerScan (Panel, Dock: Left, 650px, FixedSingle border)
    ?   ?   ??? lblHeaderScan (Label, Dock: Fill, "Scan", 648?98)
   ?   ?       • Active: Blue bg, White text, Bold 14pt
        ?   ?       • Inactive: Light Gray bg, Dark Gray text, Regular 14pt
        ?   ?
        ?   ??? headerSpotify (Panel, Dock: Left, 650px, FixedSingle border)
        ?   ?   ??? lblHeaderSpotify (Label, Dock: Fill, "Spotify", 648?98)
        ?   ?       • Active: Blue bg, White text, Bold 14pt
        ?   ?       • Inactive: Light Gray bg, Dark Gray text, Regular 14pt
        ?   ?
 ?   ??? headerSettings (Panel, Dock: Fill, ~650px, FixedSingle border)
?       ??? lblHeaderSettings (Label, Dock: Fill, "Settings", 648?98)
        ?           • Active: Blue bg, White text, Bold 14pt
        ?       • Inactive: Light Gray bg, Dark Gray text, Regular 14pt
        ?
        ??? Row 1 (100% remaining): Content Area (1950?1180)
            ??? panelScan (Panel, visible by default)
      ?   • BorderStyle: FixedSingle
      ?   • Padding: 24px all sides
            ?   • Contains: tableLayoutPanelScanMain
     ?   • Details: See ScanScreenSpecification.md
    ?
            ??? panelSpotify (Panel, hidden by default)
            ?   • BorderStyle: FixedSingle
        ?   • Padding: 24px all sides
          ?   • Contains: spotifyMainLayout (TableLayoutPanel, 6 rows)
            ?   ?   ??? Row 0: lblSpotifyInfo (info text)
       ?   ?   ??? Row 1: playlistLayout (label + combobox)
        ?   ?   ??? Row 2: progressSpotify (progress bar)
            ?   ?   ??? Row 3: buttonLayout (Discover + Add Selected buttons)
        ?   ?   ??? Row 4: chkSelectAll (checkbox)
       ?   ?   ??? Row 5: gridSpotify (data grid, fills remaining)
   ?
     ??? panelSettings (Panel, hidden by default)
       • BorderStyle: FixedSingle
             • Padding: 24px all sides
        • Contains: settingsScrollPanel (scrollable)
        ??? tableSettings (TableLayoutPanel, 2 columns, dynamic rows)
        ??? General Settings Section
     ?   ??? Music Folder (label + textbox)
             ?   ??? Artwork Size (label + numeric)
           ?   ??? JPEG Quality (label + numeric)
             ??? Spotify Settings Section
                  ?   ??? Enable Spotify (checkbox)
  ?   ??? Client ID (label + textbox)
     ?   ??? Client Secret (label + textbox)
     ?   ??? Refresh Token (label + textbox)
         ?   ??? Playlist ID (label + textbox)
            ?   ??? Redirect URI (label + textbox)
         ??? Action Buttons
       ??? tableLayoutPanelSettingsButtons
            ??? Save button (Primary Blue)
      ??? Test Spotify button (Success Green)
```

---

## Color Palette Reference

| Element | Purpose | Hex | RGB |
|---------|---------|-----|-----|
| **Primary Blue** | Active tab, primary buttons, selection | `#007ACC` | rgb(0, 122, 204) |
| **Deep Purple** | Spotify/music actions | `#673AB7` | rgb(103, 58, 183) |
| **Success Green** | Test/validation actions | `#4CAF50` | rgb(76, 175, 80) |
| **Light Gray** | Inactive tab background | `#F0F0F0` | rgb(240, 240, 240) |
| **Dark Gray** | Inactive tab text, labels | `#3C3C3C` | rgb(60, 60, 60) |
| **Very Light Gray** | Alt grid rows, borders | `#FAFAFA` | rgb(250, 250, 250) |
| **White** | Background, active elements | `#FFFFFF` | rgb(255, 255, 255) |

---

## Layout Spacing Standards

### Consistent Padding Values
- **Panel Content Padding:** 24px (all content panels)
- **TableLayoutPanel Internal Padding:** 16-24px (varies by context)
- **Button Vertical Margin:** 4px top/bottom (prevents clipping)
- **Button Horizontal Gap:** 6px (3px + 3px from adjacent margins)
- **Section Spacing:** 16-24px between major elements
- **Label/Control Spacing:** 8px vertical, 8-16px horizontal

### Border Specifications
- **Navigation Tabs:** BorderStyle.FixedSingle (1px solid gray)
- **Content Panels:** BorderStyle.FixedSingle (1px solid gray)
- **Header Container:** BorderStyle.None (clean separation)
- **Data Grids:** BorderStyle.FixedSingle (1px solid gray)

### Rounded Corner Specification
- **Radius:** 8px (all action buttons)
- **Implementation:** GraphicsPath with arc regions
- **Applied To:** All buttons via SetRoundedButtonRegion() in Form1_Load event

---

## Responsive Behavior

### Window Resize Handling
All layouts use TableLayoutPanel with percentage-based sizing and Dock properties:

- **Navigation Tabs:** Fixed 650px width for first two, Fill for third (adapts to window width)
- **Content Width:** 100% of window (minus any borders)
- **Content Height:** Fills remaining space below 100px header
- **Grid Columns:** Fill mode automatically distributes space based on FillWeight

### Minimum Window Size (Recommended)
- **Width:** 1200px (ensures readable content and button text)
- **Height:** 800px (provides adequate grid space)

### High DPI Scaling
- All measurements scale automatically via AutoScaleMode.Font
- TableLayoutPanel percentages maintain proportions
- Font sizes scale with system DPI
- Spacing values (padding, margins) scale proportionally

---

## Initialization Sequence

### Form1 Constructor
1. Call `InitializeComponent()` (creates all controls)
2. Configure txtMusicFolder as clickable (Hand cursor, ReadOnly)
3. Call `BuildHardcodedSettingsUI()` (creates Settings layout)
4. Call `BuildSpotifyUI()` (creates Spotify layout)
5. Call `ApplyScanButtonStyles()` (applies styling)
6. Call `ConfigureScanGrid()` (sets up grid columns)
7. Setup debounce timers for auto-save (3000ms)
8. Wire up all event handlers (buttons, textboxes, etc.)
9. Set application icon from resources
10. Call `InitializeNavButtons()` (setup navigation)
11. Call `BindSettingsToUi()` (load saved settings)
12. Call `UpdateScanFolderDisplay()` (show current folder)
13. Call `ShowView("Scan")` (ensure Scan is visible)

### Form1_Load Event
**Critical Step - called automatically after Form1.Show():**
1. Call `ApplyRoundedCornersToButtons()` (applies 8px radius to all action buttons)

**Without this event, buttons will have square corners!**

---

## State Management Fields

### Navigation State
- `currentSelectedPanel` (Panel?) - Tracks active navigation tab

### Settings Binding State
- `_isBindingSettings` (bool) - Prevents auto-save loops during initialization
- `_settingsUiInitialized` (bool) - Tracks if settings UI is built

### Scan State
- `_directoryValid` (bool) - Tracks if music folder is valid, enables/disables scan buttons
- `_scanRunning` (bool) - Guards scan operations, drives soft-disabled button visuals

### Spotify State
- `_spotifyPlaylistsLoaded` (bool) - Tracks if playlists have been loaded

### Debounce Timers
- `_patternDebounceTimer` (Timer, 3000ms) - Auto-save delay for pattern field
- `_albumDebounceTimer` (Timer, 3000ms) - Auto-save delay for album field

---

## Critical Implementation Notes

### Dock.Left Stacking Behavior
**Important:** When using `Dock.Left`, WinForms stacks controls in **reverse order** of addition:
- Control added **first** appears **rightmost** (or uses Dock.Fill)
- Control added **last** appears **leftmost**

**Navigation Panel Add Order:**
```csharp
header.Controls.Add(headerSettings);  // First ? Right (Dock.Fill)
header.Controls.Add(headerSpotify);   // Second ? Middle (Dock.Left)
header.Controls.Add(headerScan);      // Last ? Left (Dock.Left)
```

### Form Load Event Requirement
**The Form1.Load event MUST be wired in InitializeComponent():**
```csharp
Load += Form1_Load;
```

Without this, `ApplyRoundedCornersToButtons()` won't execute, and buttons will have square corners.

### Border Size Adjustments
When a panel has `BorderStyle.FixedSingle`:
- Border consumes 2px total (1px per side)
- Child controls must account for this in their Size calculations
- Label sizes: Panel size - 2px in each dimension

**Example:**
- Panel size: 650?100
- Border: FixedSingle (2px consumed)
- Label size: 648?98 (fits within borders)

### Content Panel Visibility
Only one content panel should be visible at any time:
- Set via `ShowView(string view)` method
- All panels occupy same position in layout
- Toggling visibility creates instant view switching

### Settings Auto-Save
The 3-second debounce on txtScanPattern and txtScanAlbum:
- Provides smooth UX (no save on every keystroke)
- Reduces file I/O operations
- Prevents settings corruption from rapid changes
- Silent failure (catch without MessageBox)

---

## Known Issues and Considerations

### Navigation Tab Width
- First two tabs are fixed at 650px
- Third tab uses Dock.Fill to consume remaining space
- On very wide windows (>2600px), Settings tab becomes disproportionately large
- Consider maximum width constraint if targeting ultra-wide displays

### Content Panel Borders
All content panels have identical borders for visual consistency:
- Creates clear separation from navigation
- Matches design pattern across all views
- 24px internal padding prevents content from touching borders

### Rounded Corners Limitation
- Requires Form1_Load event to apply
- If Designer regenerates code, ensure `Load += Form1_Load;` is preserved
- GraphicsPath creates memory overhead (minimal but measurable with many buttons)
- Region-based approach works at all DPI settings

### Settings Panel Scrolling
- Settings content uses AutoScroll for vertical overflow
- Dynamic row addition allows unlimited settings
- Performance degradation with >50 rows (unlikely in practice)
- ScrollBars appear automatically when content exceeds visible area

### Grid Performance
- DataGridView performance degrades with >1000 rows
- Consider virtual mode for large datasets
- Current implementation: Direct binding, no pagination
- Cell updates during scan may cause flicker on slower systems

### DPI Considerations
- All layouts tested at 96 DPI (100% scaling) and 144 DPI (150% scaling)
- Font scaling handled by AutoScaleMode.Font
- TableLayoutPanel percentages maintain proportions
- Fixed pixel values (e.g., 100px header) scale automatically
- Border thickness (1px) remains constant (acceptable trade-off)

---

## Implementation Checklist

### Form1.Designer.cs
- [ ] tableLayoutPanelMain: 1 column ? 2 rows (100px + 100%)
- [ ] header: No border, contains 3 navigation panels
- [ ] Navigation panels: Added in reverse order (Settings, Spotify, Scan)
- [ ] All navigation panels: BorderStyle.FixedSingle
- [ ] Label sizes: 648?98 (accounts for panel borders)
- [ ] All content panels: BorderStyle.FixedSingle, Padding(24)
- [ ] All content panels: Same location and size (stacked)
- [ ] Form1.Load event wired: `Load += Form1_Load;`

### Form1.Navigation.cs
- [ ] InitializeNavButtons() wires up click events for panels and labels
- [ ] NavigateToView(string) switches active tab and content
- [ ] ResetHeaderStates() resets all tabs to inactive style
- [ ] SetPanelSelectedState(Panel, Label) applies active styling
- [ ] ShowView(string) toggles content panel visibility

### Form1.cs
- [ ] currentSelectedPanel field tracks active navigation tab
- [ ] Constructor calls InitializeNavButtons()
- [ ] Constructor calls ShowView("Scan") for initial state
- [ ] Form1_Load calls ApplyRoundedCornersToButtons()

### Form1.SpotifyUI.cs
- [ ] BuildSpotifyUI() creates spotifyMainLayout with 6 rows
- [ ] TableLayoutPanel uses Dock.Fill and percentage sizing
- [ ] All controls properly nested in layout hierarchy
- [ ] Buttons styled via StyleDockFillButton()

### Form1.SettingsUI.cs
- [ ] BuildHardcodedSettingsUI() creates dynamic tableSettings
- [ ] 2-column layout: 20% labels, 80% controls
- [ ] AddSettingRow() helper adds rows correctly
- [ ] Section headers span both columns
- [ ] Button container nested in Column 1

### Form1.ButtonHelper.cs
- [ ] SetRoundedButtonRegion() applies 8px radius GraphicsPath
- [ ] Resize event subscription maintains corners on size changes
- [ ] ApplyRoundedCornersToButtons() called from Form1_Load

---

## Testing Checklist

### Navigation
- [ ] Clicking Scan tab activates it (blue background, white bold text)
- [ ] Clicking Spotify tab activates it (deactivates Scan)
- [ ] Clicking Settings tab activates it (deactivates Spotify)
- [ ] Clicking labels triggers same behavior as clicking panels
- [ ] Hand cursor appears when hovering over all navigation elements
- [ ] Only one tab is active at a time (mutually exclusive)

### Content Panels
- [ ] Scan panel visible by default on startup
- [ ] Clicking Spotify shows Spotify panel, hides Scan
- [ ] Clicking Settings shows Settings panel, hides Spotify
- [ ] All panels have consistent borders (FixedSingle)
- [ ] All panels have consistent padding (24px)
- [ ] Content fills full width and height appropriately

### Buttons
- [ ] All action buttons have rounded corners (8px radius)
- [ ] Button text is not clipped (4px vertical margins prevent this)
- [ ] Buttons in pairs have equal widths (50/50 split)
- [ ] Gap between paired buttons is 6px total
- [ ] Hover behavior works correctly
- [ ] Disabled state shows faded colors and prevents clicks

### Responsive Behavior
- [ ] Window resize adjusts navigation panel widths appropriately
- [ ] Content panels fill available space after resize
- [ ] Grid columns redistribute space based on FillWeight
- [ ] No horizontal scrolling required at 1200px width
- [ ] Vertical scrolling works in Settings when content overflows

### Visual Consistency
- [ ] All borders are 1px solid gray (FixedSingle)
- [ ] All action buttons use correct color palette
- [ ] All labels use correct font sizes and colors
- [ ] Active tab styling matches specification
- [ ] Inactive tab styling matches specification

---

## Architecture Principles

### 1. Consistency
- All content panels follow identical structure (border, padding)
- All navigation tabs follow identical structure (panel + label)
- All action buttons follow identical styling (rounded, margins)

### 2. Maintainability
- Navigation logic centralized in Form1.Navigation.cs
- Spotify layout built dynamically in Form1.SpotifyUI.cs
- Settings layout built dynamically in Form1.SettingsUI.cs
- Button styling centralized in Form1.SettingsUI.cs helpers

### 3. Scalability
- Dynamic row addition in Settings panel (GrowStyle.AddRows)
- Percentage-based layouts adapt to window size
- Scroll panels handle content overflow gracefully

### 4. Performance
- Only one content panel rendered at a time
- Layout calculations minimized via Dock and TableLayoutPanel
- Rounded corners applied once in Form1_Load, cached via Region

### 5. User Experience
- Large click targets (650px wide navigation tabs)
- Visual feedback (active tab highlighting)
- Hand cursor indicates interactive elements
- Smooth transitions (instant panel switching)
- Consistent spacing and alignment

---

**Document Version:** 1.0  
**Last Updated:** 2024
**Status:** Complete  
**Related Documents:** ScanScreenSpecification.md, NavigationRedesignSummary.md, UIConsistencyAndSpotifyRefactoring.md
