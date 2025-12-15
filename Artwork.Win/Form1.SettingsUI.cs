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
 tableSettings.Controls.Add(lblSettingsHeader,0, rowIndex);
 tableSettings.SetColumnSpan(lblSettingsHeader,2);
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

 // Action buttons row
 EnsureRowCount(tableSettings, rowIndex);
 var buttonContainer = new TableLayoutPanel
 {
 Dock = DockStyle.Top,
 Height =76,
 ColumnCount =2,
 RowCount =1,
 Margin = new Padding(8,24,0,4),
 Padding = new Padding(0)
 };
 buttonContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50F));
 buttonContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50F));
 buttonContainer.RowStyles.Add(new RowStyle(SizeType.Absolute, StandardButtonRowHeight));

 // Ensure designer fields exist: btnSaveSettings and btnTestSpotify
 // Style and wire buttons
 StyleDockFillButton(btnSaveSettings, "Save", ColorPrimaryBlue, isLeftButton: true);
 btnSaveSettings.Click += BtnSaveSettings_Click;

 StyleDockFillButton(btnTestSpotify, "Test Spotify Auth", ColorSuccessGreen, isLeftButton: false);
 btnTestSpotify.Click += BtnTestSpotify_Click;

 // Add buttons to container
 buttonContainer.Controls.Add(btnSaveSettings,0,0);
 buttonContainer.Controls.Add(btnTestSpotify,1,0);

 // Add container to table (spanning both columns)
 tableSettings.Controls.Add(buttonContainer,1, rowIndex);
 tableSettings.SetColumnSpan(buttonContainer,1);
 tableSettings.RowStyles.Add(new RowStyle(SizeType.AutoSize));
 rowIndex++;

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
 /// Disabled button background - Faded grey for disabled state (fallback)
 /// </summary>
 private static readonly Color ColorDisabledBackground = Color.FromArgb(189, 189, 189);
 
 /// <summary>
 /// Disabled button text - Light grey, slightly lighter than background (fallback)
 /// </summary>
 private static readonly Color ColorDisabledText = Color.FromArgb(224, 224, 224);
 
 /// <summary>
 /// Standard button row height for TableLayoutPanels - ensures consistent button heights across all screens
 /// </summary>
 private const int StandardButtonRowHeight = 60;
 #endregion

 #region Color Helpers
 /// <summary>
 /// Returns a color blended toward the target by the specified amount (0..1).
 /// </summary>
 private static Color Blend(Color source, Color target, double amount)
 {
 amount = Math.Clamp(amount,0d,1d);
 int r = (int)Math.Round(source.R + (target.R - source.R) * amount);
 int g = (int)Math.Round(source.G + (target.G - source.G) * amount);
 int b = (int)Math.Round(source.B + (target.B - source.B) * amount);
 return Color.FromArgb(r, g, b);
 }

 /// <summary>
 /// Lightens a color by blending it toward white.
 /// </summary>
 private static Color Lighten(Color color, double amount)
 {
 return Blend(color, Color.White, amount);
 }

 /// <summary>
 /// Computes disabled background/text colors derived from a base color.
 /// Background is blended toward a neutral grey, and text is a lighter shade for contrast.
 /// </summary>
 private static void ComputeDisabledColors(Color baseBackground, out Color disabledBackground, out Color disabledText)
 {
 // Blend 65% toward a neutral light grey to create a faded version of the base color
 var neutralGrey = Color.FromArgb(210,210,210);
 disabledBackground = Blend(baseBackground, neutralGrey,0.65);
 // Ensure text is readable: lighten the disabled background by ~20%
 disabledText = Lighten(disabledBackground,0.20);
 }
 #endregion

 /// <summary>
 /// Centralizes checkbox styling across all screens
 /// </summary>
 private static void StyleCheckBox(CheckBox checkbox, string text)
 {
 checkbox.Text = text;
 checkbox.AutoSize = true;
 checkbox.Dock = DockStyle.Left;
 checkbox.Margin = new Padding(8,4,0,4);
 checkbox.Font = new Font("Segoe UI",10F);
 checkbox.ForeColor = Color.FromArgb(60,60,60);
 }

 /// <summary>
 /// Centralizes primary action button styling (e.g., Save, Discover, Scan+Embed)
 /// </summary>
 private static void StylePrimaryButton(Button button, string text, Color? backgroundColor = null)
 {
 var baseBg = backgroundColor ?? ColorPrimaryBlue;
 ComputeDisabledColors(baseBg, out var disabledBg, out var disabledFg);

 button.Text = text;
 button.BackColor = baseBg;
 button.FlatStyle = FlatStyle.Flat;
 button.FlatAppearance.BorderSize =0;
 button.Font = new Font("Segoe UI",9F, FontStyle.Bold);
 button.ForeColor = Color.White;
 button.UseVisualStyleBackColor = false;

 // Configure disabled state appearance
 button.FlatAppearance.MouseOverBackColor = baseBg;
 button.FlatAppearance.MouseDownBackColor = baseBg;

 void ApplyState()
 {
 if (!button.Enabled)
 {
 button.BackColor = disabledBg;
 button.ForeColor = disabledFg;
 }
 else
 {
 button.BackColor = baseBg;
 button.ForeColor = Color.White;
 }
 }

 button.EnabledChanged += (s, e) => ApplyState();
 // Apply once in case the button starts disabled
 ApplyState();
 }

 /// <summary>
 /// Centralizes secondary action button styling (e.g., Test Spotify Auth, Add selected)
 /// </summary>
 private static void StyleSecondaryButton(Button button, string text, Color? backgroundColor = null)
 {
 var baseBg = backgroundColor ?? ColorSuccessGreen;
 ComputeDisabledColors(baseBg, out var disabledBg, out var disabledFg);

 button.Text = text;
 button.BackColor = baseBg;
 button.FlatStyle = FlatStyle.Flat;
 button.FlatAppearance.BorderSize =0;
 button.Font = new Font("Segoe UI",9F, FontStyle.Bold);
 button.ForeColor = Color.White;
 button.UseVisualStyleBackColor = false;

 // Configure disabled state appearance
 button.FlatAppearance.MouseOverBackColor = baseBg;
 button.FlatAppearance.MouseDownBackColor = baseBg;

 void ApplyState()
 {
 if (!button.Enabled)
 {
 button.BackColor = disabledBg;
 button.ForeColor = disabledFg;
 }
 else
 {
 button.BackColor = baseBg;
 button.ForeColor = Color.White;
 }
 }

 button.EnabledChanged += (s, e) => ApplyState();
 ApplyState();
 }

 /// <summary>
 /// Centralizes button styling for buttons in TableLayoutPanel with Dock.Fill
 /// </summary>
 private static void StyleDockFillButton(Button button, string text, Color backgroundColor, bool isLeftButton)
 {
 var baseBg = backgroundColor;
 ComputeDisabledColors(baseBg, out var disabledBg, out var disabledFg);

 button.Dock = DockStyle.Fill;
 button.Text = text;
 button.BackColor = baseBg;
 button.FlatStyle = FlatStyle.Flat;
 button.FlatAppearance.BorderSize =0;
 button.Font = new Font("Segoe UI",9F, FontStyle.Bold);
 button.ForeColor = Color.White;
 button.UseVisualStyleBackColor = false;

 // Apply margin with8px vertical padding to prevent clipping of rounded corners
 //6px horizontal spacing between buttons (either left or right)
 button.Margin = isLeftButton
 ? new Padding(0,8,6,8) // Left button: no left margin,6px right gap
 : new Padding(6,8,0,8); // Right button:6px left gap, no right margin

 // Configure disabled state appearance
 button.FlatAppearance.MouseOverBackColor = baseBg;
 button.FlatAppearance.MouseDownBackColor = baseBg;

 void ApplyState()
 {
 if (!button.Enabled)
 {
 button.BackColor = disabledBg;
 button.ForeColor = disabledFg;
 }
 else
 {
 button.BackColor = baseBg;
 button.ForeColor = Color.White;
 }
 }

 button.EnabledChanged += (s, e) => ApplyState();
 ApplyState();
 }

 /// <summary>
 /// Centralizes flat button styling (e.g., Browse, Report Only)
 /// </summary>
 private static void StyleFlatButton(Button button, string text, Color? backgroundColor = null)
 {
 var baseBg = backgroundColor ?? ColorPrimaryBlue;
 ComputeDisabledColors(baseBg, out var disabledBg, out var disabledFg);

 button.Text = text;
 button.BackColor = baseBg;
 button.FlatStyle = FlatStyle.Flat;
 button.FlatAppearance.BorderSize =0;
 button.Font = new Font("Segoe UI",9F, FontStyle.Bold);
 button.ForeColor = backgroundColor.HasValue ? Color.White : Color.FromArgb(60,60,60);

 // Configure disabled state appearance
 var originalBg = baseBg;
 button.FlatAppearance.MouseOverBackColor = originalBg;
 button.FlatAppearance.MouseDownBackColor = originalBg;

 void ApplyState()
 {
 if (!button.Enabled)
 {
 button.BackColor = disabledBg;
 // Always keep text lighter than disabled background for readability
 button.ForeColor = disabledFg;
 }
 else
 {
 button.BackColor = originalBg;
 button.ForeColor = backgroundColor.HasValue ? Color.White : Color.FromArgb(60,60,60);
 }
 }

 button.EnabledChanged += (s, e) => ApplyState();
 ApplyState();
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

 // Use Dock.Fill to ensure controls stretch to fill the full column width
 // Remove any restrictive MaximumSize settings
 control.Dock = DockStyle.Fill;
 control.Margin = new Padding(8, 4, 0, 4);
 control.MaximumSize = Size.Empty; // Clear any width restrictions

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
