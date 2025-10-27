namespace Artwork.Win;

public partial class Form1
{
 private void BuildHardcodedSettingsUI()
 {
 // Create the main table layout panel
 var tableSettings = new TableLayoutPanel
 {
 // For proper scrolling: let the content autosize and dock to top
 AutoSize = true,
 AutoSizeMode = AutoSizeMode.GrowAndShrink,
 Dock = DockStyle.Top,
 ColumnCount =2,
 RowCount =0,
 Padding = new Padding(16),
 Margin = new Padding(0),
 GrowStyle = TableLayoutPanelGrowStyle.AddRows
 };

 tableSettings.ColumnStyles.Clear();
 tableSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,20F));
 tableSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,80F));

 // Set column styles:20% for labels,80% for controls

 // Ensure the parent panel scrolls when content overflows
 settingsScrollPanel.Controls.Clear();
 settingsScrollPanel.AutoScroll = true;
 settingsScrollPanel.Controls.Add(tableSettings);

 int rowIndex =0;

 var lblSettingsHeader = new Label
 {
 Text = "General Settings:",
 AutoSize = true,
 Anchor = AnchorStyles.Left | AnchorStyles.Top,
 Font = new Font("Segoe UI",11F, FontStyle.Bold),
 Margin = new Padding(0,0,0,24)
 };
 tableSettings.Controls.Add(lblSettingsHeader, 0, rowIndex);
 tableSettings.SetColumnSpan(lblSettingsHeader, 2);
 rowIndex++;

 // Create a dedicated TextBox for Settings screen music folder display with browse button
 var txtSettingsMusicFolder = new TextBox
 {
 Text = "",
 Font = new Font("Segoe UI", 9F),
 ReadOnly = true,
 BorderStyle = BorderStyle.FixedSingle,
 Cursor = Cursors.Hand,
 Dock = DockStyle.Fill
 };
 txtSettingsMusicFolder.Click += BtnOpenScanFolder_Click;
 
 // Store reference so we can update it during binding
 this.txtSettingsMusicFolder = txtSettingsMusicFolder;

 // Add Music Folder row with dedicated control
 AddSettingRow(tableSettings, rowIndex++, "Music Folder:", txtSettingsMusicFolder);
 AddSettingRow(tableSettings, rowIndex++, "Artwork Size:", numArtworkSize);
 AddSettingRow(tableSettings, rowIndex++, "JPEG Quality:", numJpegQuality);
 // Removed: Default Playlist row - moved to Spotify screen

 // Spotify section header
 //EnsureRowCount(tableSettings, rowIndex);
 var lblSpotifyHeader = new Label
 {
 Text = "Spotify Settings:",
 AutoSize = true,
 Anchor = AnchorStyles.Left | AnchorStyles.Top,
 Font = new Font("Segoe UI",11F, FontStyle.Bold),
 Margin = new Padding(0,40,0,24)
 };
 tableSettings.Controls.Add(lblSpotifyHeader,0, rowIndex);
 tableSettings.SetColumnSpan(lblSpotifyHeader,2);
 //tableSettings.RowStyles.Add(new RowStyle(SizeType.AutoSize));
 rowIndex++;

 // Spotify checkbox
 EnsureRowCount(tableSettings, rowIndex);
 StyleCheckBox(chkEnableSpotify, "Enable Spotify Sync");
 tableSettings.Controls.Add(chkEnableSpotify,1, rowIndex);
 tableSettings.RowStyles.Add(new RowStyle(SizeType.AutoSize));
 rowIndex++;

 // Spotify controls
 AddSettingRow(tableSettings, rowIndex++, "Client ID:", txtSpotifyClientId);
 AddSettingRow(tableSettings, rowIndex++, "Client Secret:", txtSpotifyClientSecret);
 AddSettingRow(tableSettings, rowIndex++, "Refresh Token:", txtSpotifyRefreshToken);
 AddSettingRow(tableSettings, rowIndex++, "Playlist ID:", txtSpotifyPlaylistId);
 AddSettingRow(tableSettings, rowIndex++, "Redirect URI:", txtSpotifyRedirectUri);

 // No spacer percent row here; AutoSize + parent AutoScroll handles overflow
 }

 #region Color Constants
 /// <summary>
 /// Primary Blue - Main action buttons (Save, Scan, Browse)
 /// </summary>
 private static readonly Color ColorPrimaryBlue = Color.FromArgb(33, 150, 243);

 /// <summary>
 /// Deep Purple - Spotify/music-related actions (Discover)
 /// Material Design Deep Purple 500
 /// </summary>
 private static readonly Color ColorDeepPurple = Color.FromArgb(103, 58, 183);

 /// <summary>
 /// Success Green - Secondary actions (Test, Add) - Currently used for: Test Spotify Auth button
 /// Material Design Green 500
 /// </summary>
 private static readonly Color ColorSuccessGreen = Color.FromArgb(76, 175, 80);
 
 /// <summary>
 /// Standard button row height for TableLayoutPanels - ensures consistent button heights across all screens
 /// </summary>
 private const int StandardButtonRowHeight = 60;
 #endregion

 /// <summary>
 /// Centralizes checkbox styling across all screens
 /// </summary>
 private static void StyleCheckBox(CheckBox checkbox, string text)
 {
 checkbox.Text = text;
 checkbox.AutoSize = true;
 checkbox.Dock = DockStyle.Left;
 checkbox.Margin = new Padding(8, 4, 0, 4);
 checkbox.Font = new Font("Segoe UI", 10F);
 checkbox.ForeColor = Color.FromArgb(60, 60, 60);
 }

 /// <summary>
 /// Centralizes primary action button styling (e.g., Save, Discover, Scan+Embed)
 /// </summary>
 private static void StylePrimaryButton(Button button, string text, Color? backgroundColor = null)
 {
 button.Text = text;
 button.BackColor = backgroundColor ?? ColorPrimaryBlue;
 button.FlatStyle = FlatStyle.Flat;
 button.FlatAppearance.BorderSize = 0;
 button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
 button.ForeColor = Color.White;
 button.UseVisualStyleBackColor = false;
 }

 /// <summary>
 /// Centralizes secondary action button styling (e.g., Test Spotify Auth, Add selected)
 /// </summary>
 private static void StyleSecondaryButton(Button button, string text, Color? backgroundColor = null)
 {
 button.Text = text;
 button.BackColor = backgroundColor ?? ColorSuccessGreen;
 button.FlatStyle = FlatStyle.Flat;
 button.FlatAppearance.BorderSize = 0;
 button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
 button.ForeColor = Color.White;
 button.UseVisualStyleBackColor = false;
 }

 /// <summary>
 /// Centralizes button styling for buttons in TableLayoutPanel with Dock.Fill
 /// </summary>
 private static void StyleDockFillButton(Button button, string text, Color backgroundColor, bool isLeftButton)
 {
 button.Dock = DockStyle.Fill;
 button.Text = text;
 button.BackColor = backgroundColor;
 button.FlatStyle = FlatStyle.Flat;
 button.FlatAppearance.BorderSize = 0;
 button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
 button.ForeColor = Color.White;
 button.UseVisualStyleBackColor = false;
 
 // Apply margin with 4px vertical padding to prevent clipping
 // 3px horizontal spacing between buttons (either left or right)
 button.Margin = isLeftButton 
 ? new Padding(0, 4, 3, 4)  // Left button: no left margin, 3px right gap
 : new Padding(3, 4, 0, 4); // Right button: 3px left gap, no right margin
 }

 /// <summary>
 /// Centralizes flat button styling (e.g., Browse, Report Only)
 /// </summary>
 private static void StyleFlatButton(Button button, string text, Color? backgroundColor = null)
 {
 button.Text = text;
 button.BackColor = backgroundColor ?? ColorPrimaryBlue;
 button.FlatStyle = FlatStyle.Flat;
 button.FlatAppearance.BorderSize = 0;
 button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
 button.ForeColor = backgroundColor.HasValue ? Color.White : Color.FromArgb(60, 60, 60);
 }

 private static void AddSettingRow(TableLayoutPanel table, int row, string labelText, Control control)
 {
 EnsureRowCount(table, row);

 var lbl = new Label
 {
 Text = labelText,
 AutoSize = true,
 // Top-align to avoid vertical centering when the row grows
 Anchor = AnchorStyles.Left | AnchorStyles.Top,
 Font = new Font("Segoe UI",10F),
 Margin = new Padding(0,8,8,4)
 };

 // Stretch horizontally, keep top alignment vertically (avoid Dock=Fill which can cause centering)
 control.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
 control.Margin = new Padding(8,4,0,4);

 table.Controls.Add(lbl,0, row);
 table.Controls.Add(control,1, row);
 table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
 }

 private static void EnsureRowCount(TableLayoutPanel table, int rowIndex)
 {
 if (table.RowCount <= rowIndex)
 {
 table.RowCount = rowIndex +1;
 }
 }
}
