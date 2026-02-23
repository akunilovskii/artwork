using System; // Added for Action
using System.Drawing;
using System.Windows.Forms;

namespace Artwork.Win;

public partial class Form1
{
 private void BuildSpotifyUI()
 {
 // Clear existing controls - we'll rebuild with a proper TableLayoutPanel structure
 panelSpotify.Controls.Clear();

 // Create main TableLayoutPanel for Spotify screen - EXACTLY match Scan screen structure
 var spotifyMainLayout = new TableLayoutPanel
 {
 Dock = DockStyle.Fill,
 ColumnCount =1,
 RowCount =5,
 Margin = new Padding(0),
 Padding = new Padding(0), // No padding - panelSpotify already has Padding =24
 Location = new Point(0,0),
 Name = "spotifyMainLayout"
 };

 // Configure column styles - match Scan screen
 spotifyMainLayout.ColumnStyles.Clear();
 spotifyMainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100F));

 // Configure row styles - EXACTLY match Scan screen
 spotifyMainLayout.RowStyles.Clear();
 spotifyMainLayout.RowStyles.Add(new RowStyle()); // Row0: Folder input (AutoSize)
 spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,76F)); // Row1: Buttons
 spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,39F)); // Row2: Progress label
 spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,39F)); // Row3: Progress bar
 spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100F)); // Row4: Grid (fills remaining)

 int rowIndex =0;

 // Row0: Folder input - EXACTLY match tableLayoutPanelScanInputs structure
 var spotifyInputsLayout = new TableLayoutPanel
 {
 AutoSize = true,
 Dock = DockStyle.Top, // Match Scan screen
 ColumnCount =3,
 RowCount =3, // Match Scan screen -3 rows
 Margin = new Padding(0),
 Padding = new Padding(24,24,24,0), // Match Scan screen
 Location = new Point(0,0),
 Name = "spotifyInputsLayout"
 };
 spotifyInputsLayout.ColumnStyles.Add(new ColumnStyle()); // Match Scan screen
 spotifyInputsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Match Scan screen
 spotifyInputsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100F)); // Match Scan screen
 spotifyInputsLayout.RowStyles.Add(new RowStyle()); // Row0: Music folder
 spotifyInputsLayout.RowStyles.Add(new RowStyle()); // Row1: Playlist dropdown
 spotifyInputsLayout.RowStyles.Add(new RowStyle()); // Row2: Third element (to be determined)

 // Ensure controls exist
 if (lblSpotifyFolder == null)
 {
 lblSpotifyFolder = new Label();
 }
 if (txtSpotifyFolder == null)
 {
 txtSpotifyFolder = new TextBox();
 }
 if (lblSpotifyPlaylist == null)
 {
 lblSpotifyPlaylist = new Label();
 }
 if (cmbSpotifyPlaylist == null)
 {
 cmbSpotifyPlaylist = new ComboBox();
 }

 // Remove controls from any previous parent
 if (lblSpotifyFolder.Parent != null)
 {
 lblSpotifyFolder.Parent.Controls.Remove(lblSpotifyFolder);
 }
 if (txtSpotifyFolder.Parent != null)
 {
 txtSpotifyFolder.Parent.Controls.Remove(txtSpotifyFolder);
 }
 if (lblSpotifyPlaylist.Parent != null)
 {
 lblSpotifyPlaylist.Parent.Controls.Remove(lblSpotifyPlaylist);
 }
 if (cmbSpotifyPlaylist.Parent != null)
 {
 cmbSpotifyPlaylist.Parent.Controls.Remove(cmbSpotifyPlaylist);
 }

 // Row0: Music folder - match lblMusicFolder exactly
 lblSpotifyFolder.Anchor = AnchorStyles.Left;
 lblSpotifyFolder.AutoSize = true;
 lblSpotifyFolder.Font = new Font("Segoe UI",10F);
 lblSpotifyFolder.ForeColor = Color.FromArgb(60,60,60);
 lblSpotifyFolder.Margin = new Padding(0,8,16,8);
 lblSpotifyFolder.Name = "lblSpotifyFolder";
 lblSpotifyFolder.Text = "Music folder:";
 lblSpotifyFolder.TextAlign = ContentAlignment.MiddleLeft;
 lblSpotifyFolder.TabIndex =0;
 lblSpotifyFolder.Visible = true;
 spotifyInputsLayout.Controls.Add(lblSpotifyFolder,0,0);

 // Configure textbox - match txtMusicFolder exactly
 txtSpotifyFolder.Dock = DockStyle.Fill;
 txtSpotifyFolder.Font = new Font("Segoe UI",9F);
 txtSpotifyFolder.Margin = new Padding(0,8,0,8);
 txtSpotifyFolder.MaximumSize = new Size(0,32);
 txtSpotifyFolder.Name = "txtSpotifyFolder";
 txtSpotifyFolder.ReadOnly = true;
 txtSpotifyFolder.BorderStyle = BorderStyle.FixedSingle;
 txtSpotifyFolder.Cursor = Cursors.Hand;
 txtSpotifyFolder.TabIndex =1;
 txtSpotifyFolder.Visible = true;
 // Remove existing handler if any, then add new one
 txtSpotifyFolder.Click -= BtnOpenSpotifyFolder_Click;
 txtSpotifyFolder.Click += BtnOpenSpotifyFolder_Click;
 spotifyInputsLayout.Controls.Add(txtSpotifyFolder,1,0);
 spotifyInputsLayout.SetColumnSpan(txtSpotifyFolder,2); // Match Scan screen

 // Row1: Playlist dropdown - match Scan screen pattern row structure
 lblSpotifyPlaylist.Anchor = AnchorStyles.Left;
 lblSpotifyPlaylist.AutoSize = true;
 lblSpotifyPlaylist.Font = new Font("Segoe UI",10F);
 lblSpotifyPlaylist.ForeColor = Color.FromArgb(60,60,60);
 lblSpotifyPlaylist.Margin = new Padding(0,8,16,8);
 lblSpotifyPlaylist.Name = "lblSpotifyPlaylist";
 lblSpotifyPlaylist.Text = "Playlist:";
 lblSpotifyPlaylist.TextAlign = ContentAlignment.MiddleLeft;
 lblSpotifyPlaylist.TabIndex =2;
 lblSpotifyPlaylist.Visible = true;
 spotifyInputsLayout.Controls.Add(lblSpotifyPlaylist,0,1);

 // Playlist combobox - match Scan screen textbox structure
 cmbSpotifyPlaylist.Dock = DockStyle.Fill;
 cmbSpotifyPlaylist.Font = new Font("Segoe UI",9F);
 cmbSpotifyPlaylist.FormattingEnabled = true;
 cmbSpotifyPlaylist.Margin = new Padding(0,8,0,8);
 cmbSpotifyPlaylist.MaximumSize = new Size(0,32);
 cmbSpotifyPlaylist.Name = "cmbSpotifyPlaylist";
 cmbSpotifyPlaylist.TabIndex =3;
 cmbSpotifyPlaylist.Visible = true;
 cmbSpotifyPlaylist.SelectedIndexChanged -= CmbSpotifyPlaylist_SelectedIndexChanged;
 cmbSpotifyPlaylist.SelectedIndexChanged += CmbSpotifyPlaylist_SelectedIndexChanged;
 spotifyInputsLayout.Controls.Add(cmbSpotifyPlaylist,1,1);
 spotifyInputsLayout.SetColumnSpan(cmbSpotifyPlaylist,2); // Span2 columns like textbox

 // Row2: Placeholder element to match Scan screen row2 height
 // Add an invisible label spanning all columns to maintain row height
 var placeholderLabel = new Label
 {
 Dock = DockStyle.Fill,
 Margin = new Padding(0,8,0,8), // Match Scan screen row2 margin
 MinimumSize = new Size(0,32), // Match textbox height in Scan screen
 Visible = false // Invisible placeholder
 };
 spotifyInputsLayout.Controls.Add(placeholderLabel,0,2);
 spotifyInputsLayout.SetColumnSpan(placeholderLabel,3); // Span all3 columns

 spotifyMainLayout.Controls.Add(spotifyInputsLayout,0, rowIndex++);

 // Row1: Button TableLayoutPanel - EXACTLY match tableLayoutPanelScanButtons
 var buttonLayout = new TableLayoutPanel
 {
 Dock = DockStyle.Fill, // Match Scan screen
 ColumnCount =2,
 RowCount =1,
 Margin = new Padding(0,16,0,0), // Match Scan screen
 Padding = new Padding(24,0,24,0), // Match Scan screen
 Location = new Point(0,0),
 Name = "spotifyButtonLayout"
 };
 buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50F)); // Match Scan screen
 buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50F)); // Match Scan screen
 buttonLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100F)); // Match Scan screen

 // Remove buttons from any previous parent
 if (btnSpotifyDiscover.Parent != null)
 {
 btnSpotifyDiscover.Parent.Controls.Remove(btnSpotifyDiscover);
 }
 if (btnSpotifyAddSelected.Parent != null)
 {
 btnSpotifyAddSelected.Parent.Controls.Remove(btnSpotifyAddSelected);
 }

 // Discover button (left) - match btnScanReportOnly style
 StyleDockFillButton(btnSpotifyDiscover, "Discover", Color.FromArgb(103,58,183), isLeftButton: true);
 btnSpotifyDiscover.Click -= BtnSpotifyDiscover_Click;
 btnSpotifyDiscover.Click += BtnSpotifyDiscover_Click;
 btnSpotifyDiscover.Visible = true;
 buttonLayout.Controls.Add(btnSpotifyDiscover,0,0);

 // Add selected button (right) - match btnScanStart style
 StyleDockFillButton(btnSpotifyAddSelected, "Add selected", Color.FromArgb(33,150,243), isLeftButton: false);
 btnSpotifyAddSelected.Click -= BtnSpotifyAddSelected_Click;
 btnSpotifyAddSelected.Click += BtnSpotifyAddSelected_Click;
 btnSpotifyAddSelected.Visible = true;
 buttonLayout.Controls.Add(btnSpotifyAddSelected,1,0);

 spotifyMainLayout.Controls.Add(buttonLayout,0, rowIndex++);

 // Row2: Progress label - EXACTLY match lblScanProgress
 // Remove label from any previous parent
 if (lblSpotifyInfo.Parent != null)
 {
 lblSpotifyInfo.Parent.Controls.Remove(lblSpotifyInfo);
 }

 lblSpotifyInfo.AutoEllipsis = true;
 lblSpotifyInfo.AutoSize = false;
 lblSpotifyInfo.Dock = DockStyle.Fill; // Match Scan screen
 lblSpotifyInfo.Font = new Font("Segoe UI",9F);
 lblSpotifyInfo.ForeColor = Color.FromArgb(60,60,60);
 lblSpotifyInfo.Margin = new Padding(24,0,24,0); // Match Scan screen
 lblSpotifyInfo.MinimumSize = new Size(0,39);
 lblSpotifyInfo.MaximumSize = new Size(0,39);
 lblSpotifyInfo.Text = "";
 lblSpotifyInfo.TextAlign = ContentAlignment.MiddleLeft;
 lblSpotifyInfo.TabIndex =2;
 lblSpotifyInfo.Visible = true;
 spotifyMainLayout.Controls.Add(lblSpotifyInfo,0, rowIndex++);

 // Row3: Progress Bar - EXACTLY match progressScan
 if (progressSpotify == null)
 {
 progressSpotify = new SegmentedProgressBar();
 }
 // Remove progress bar from any previous parent
 if (progressSpotify.Parent != null)
 {
 progressSpotify.Parent.Controls.Remove(progressSpotify);
 }
 progressSpotify.Dock = DockStyle.Fill; // Match Scan screen
 progressSpotify.Margin = new Padding(24,0,24,0); // Match Scan screen
 progressSpotify.Name = "progressSpotify";
 progressSpotify.TabIndex =3;
 progressSpotify.Visible = true;
 spotifyMainLayout.Controls.Add(progressSpotify,0, rowIndex++);

 // Row4: Grid - EXACTLY match gridScanLog
 // Remove grid from any previous parent
 if (gridSpotify.Parent != null)
 {
 gridSpotify.Parent.Controls.Remove(gridSpotify);
 }
 gridSpotify.Dock = DockStyle.Fill;
 gridSpotify.Margin = new Padding(24,16,24,24); // Match Scan screen exactly
 gridSpotify.BackgroundColor = Color.White;
 gridSpotify.BorderStyle = BorderStyle.FixedSingle;
 gridSpotify.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize; // Match Scan screen
 gridSpotify.Font = new Font("Segoe UI",9F);
 gridSpotify.AllowUserToAddRows = false;
 gridSpotify.AllowUserToDeleteRows = false;
 gridSpotify.AllowUserToResizeRows = false;
 gridSpotify.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
 gridSpotify.MultiSelect = true; // Keep true for Spotify (different from Scan screen)
 gridSpotify.RowHeadersVisible = false;
 gridSpotify.RowHeadersWidth =51; // Match Scan screen
 gridSpotify.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
 gridSpotify.TabIndex =4;
 gridSpotify.Visible = true;

 // Configure grid columns upfront (like Scan screen)
 ConfigureSpotifyGrid();

 // Wire grid events for checkbox / selection synchronization
 gridSpotify.CurrentCellDirtyStateChanged -= GridSpotify_CurrentCellDirtyStateChanged;
 gridSpotify.CurrentCellDirtyStateChanged += GridSpotify_CurrentCellDirtyStateChanged;
 gridSpotify.CellValueChanged -= GridSpotify_CellValueChanged;
 gridSpotify.CellValueChanged += GridSpotify_CellValueChanged;
 gridSpotify.SelectionChanged -= GridSpotify_SelectionChanged;
 gridSpotify.SelectionChanged += GridSpotify_SelectionChanged;

 spotifyMainLayout.Controls.Add(gridSpotify,0, rowIndex++);

 // Create and position floating header checkbox for Select column
 EnsureHeaderCheckBox();

 // Hide the legacy Select All checkbox now that header checkbox is used
 chkSelectAll.Visible = false;

 // Add main layout to panel - this is the key step!
 panelSpotify.Controls.Add(spotifyMainLayout);

 // Force layout update
 panelSpotify.PerformLayout();
 spotifyMainLayout.PerformLayout();

 // Apply rounded corners to buttons after layout is complete WITHOUT calling BeginInvoke before handle creation.
 AttachSpotifyButtonCornerHandler(spotifyMainLayout);
 }

 // Attach a one-time layout handler that applies rounded corners safely after sizing.
 private void AttachSpotifyButtonCornerHandler(TableLayoutPanel spotifyMainLayout)
 {
 void OnLayout(object? sender, LayoutEventArgs e)
 {
 spotifyMainLayout.Layout -= OnLayout; // run once
 ApplySpotifyButtonCorners();
 }

 if (IsHandleCreated)
 {
 spotifyMainLayout.Layout += OnLayout;
 }
 else
 {
 HandleCreated += (_, __) => spotifyMainLayout.Layout += OnLayout;
 }
 }

 private void ApplySpotifyButtonCorners()
 {
 if (!btnSpotifyDiscover.IsDisposed && btnSpotifyDiscover.Width >0 && btnSpotifyDiscover.Height >0)
 {
 SetRoundedButtonRegion(btnSpotifyDiscover,8);
 }
 if (!btnSpotifyAddSelected.IsDisposed && btnSpotifyAddSelected.Width >0 && btnSpotifyAddSelected.Height >0)
 {
 SetRoundedButtonRegion(btnSpotifyAddSelected,8);
 }
 }

 /// <summary>
 /// Configure Spotify grid columns and styling (called during initialization)
 /// </summary>
 private void ConfigureSpotifyGrid()
 {
 gridSpotify.Columns.Clear();

 // Ensure grid allows editing for the Select checkbox column
 gridSpotify.ReadOnly = false;

 // Add columns
 var selectCol = new DataGridViewCheckBoxColumn
 {
 Name = "Select",
 HeaderText = "Select",
 Width =60,
 FillWeight =8,
 ThreeState = false,
 ReadOnly = false
 };
 gridSpotify.Columns.Add(selectCol);

 gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
 {
 Name = "File",
 HeaderText = "File",
 FillWeight =15,
 ReadOnly = true
 });

 gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
 {
 Name = "LocalArtist",
 HeaderText = "Local Artist",
 FillWeight =18,
 ReadOnly = true
 });

 gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
 {
 Name = "LocalTitle",
 HeaderText = "Local Title",
 FillWeight =18,
 ReadOnly = true
 });

 gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
 {
 Name = "RemoteArtist",
 HeaderText = "Remote Artist",
 FillWeight =18,
 ReadOnly = true
 });

 gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
 {
 Name = "RemoteTitle",
 HeaderText = "Remote Title",
 FillWeight =18,
 ReadOnly = true
 });

 // Status column shows 'Not found' for missing candidates
 gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
 {
 Name = "Status",
 HeaderText = "Status",
 FillWeight =8,
 ReadOnly = true
 });

 gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
 {
 Name = "RemoteUri",
 HeaderText = "Remote Uri",
 FillWeight =5,
 Visible = false, // Hide URI column but keep it for data
 ReadOnly = true
 });

 // Apply grid styling (match Scan screen)
 gridSpotify.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240,240,240);
 gridSpotify.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(50,50,50);
 gridSpotify.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI",9F, FontStyle.Bold);
 gridSpotify.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(240,240,240);

 gridSpotify.DefaultCellStyle.SelectionBackColor = Color.FromArgb(33,150,243);
 gridSpotify.DefaultCellStyle.SelectionForeColor = Color.White;
 gridSpotify.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250,250,250);

 // Row height per specification
 gridSpotify.RowTemplate.Height =32;
 }
}
