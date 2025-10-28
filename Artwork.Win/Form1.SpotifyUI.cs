using System.Drawing;
using System.Windows.Forms;

namespace Artwork.Win;

public partial class Form1
{
    private void BuildSpotifyUI()
    {
        // Clear existing controls - we'll rebuild with a proper TableLayoutPanel structure
        panelSpotify.Controls.Clear();

        // Create main TableLayoutPanel for Spotify screen
        var spotifyMainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Margin = new Padding(0),
            Padding = new Padding(24), // Match panelScan padding
            Location = new Point(0, 0),
            Name = "spotifyMainLayout"
        };

        // Configure column styles
        spotifyMainLayout.ColumnStyles.Clear();
        spotifyMainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        // Configure row styles
        spotifyMainLayout.RowStyles.Clear();
        spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Info label
        spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Playlist selection
        spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Progress bar
        spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F)); // Buttons
        spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Select All checkbox
        spotifyMainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Grid (fills remaining)

        int rowIndex = 0;

        // Row 0: Info Label
        lblSpotifyInfo.AutoSize = true;
        lblSpotifyInfo.Dock = DockStyle.Top;
        lblSpotifyInfo.Font = new Font("Segoe UI", 10F);
        lblSpotifyInfo.ForeColor = Color.FromArgb(60, 60, 60);
        lblSpotifyInfo.Margin = new Padding(0, 0, 0, 16);
        lblSpotifyInfo.Padding = new Padding(0);
        lblSpotifyInfo.Text = "Discover candidates, then add selected to playlist.";
        lblSpotifyInfo.TabIndex = 0;
        spotifyMainLayout.Controls.Add(lblSpotifyInfo, 0, rowIndex++);

        // Row 1: Playlist selection (label + combobox in nested table)
        var playlistLayout = new TableLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 16),
            Padding = new Padding(0)
        };
        playlistLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        playlistLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        playlistLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        lblSpotifyPlaylist.AutoSize = true;
        lblSpotifyPlaylist.Anchor = AnchorStyles.Left;
        lblSpotifyPlaylist.Font = new Font("Segoe UI", 10F);
        lblSpotifyPlaylist.ForeColor = Color.FromArgb(60, 60, 60);
        lblSpotifyPlaylist.Margin = new Padding(0, 0, 16, 0);
        lblSpotifyPlaylist.Text = "Target playlist:";
        lblSpotifyPlaylist.TabIndex = 1;
        playlistLayout.Controls.Add(lblSpotifyPlaylist, 0, 0);

        cmbSpotifyPlaylist.Dock = DockStyle.Fill;
        cmbSpotifyPlaylist.Font = new Font("Segoe UI", 9F);
        cmbSpotifyPlaylist.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbSpotifyPlaylist.Margin = new Padding(0);
        cmbSpotifyPlaylist.MaximumSize = new Size(500, 0);
        cmbSpotifyPlaylist.TabIndex = 2;
        cmbSpotifyPlaylist.SelectedIndexChanged += CmbSpotifyPlaylist_SelectedIndexChanged;
        cmbSpotifyPlaylist.Items.Add("Loading playlists...");
        cmbSpotifyPlaylist.SelectedIndex = 0;
        playlistLayout.Controls.Add(cmbSpotifyPlaylist, 1, 0);

        spotifyMainLayout.Controls.Add(playlistLayout, 0, rowIndex++);

        // Ensure progressSpotify exists (custom control may not be instantiated by designer)
        if (progressSpotify == null)
        {
            progressSpotify = new SegmentedProgressBar();
        }

        // Row 2: Progress Bar
        progressSpotify.Dock = DockStyle.Top;
        progressSpotify.Height = 39;
        progressSpotify.Margin = new Padding(0, 0, 0, 16);
        progressSpotify.TabIndex = 3;
        spotifyMainLayout.Controls.Add(progressSpotify, 0, rowIndex++);

        // Row 3: Button TableLayoutPanel
        var buttonLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 16),
            Padding = new Padding(0),
            Height = 76
        };
        buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        buttonLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // Discover button (left)
        StyleDockFillButton(btnSpotifyDiscover, "Discover", Color.FromArgb(103, 58, 183), isLeftButton: true);
        btnSpotifyDiscover.Click += BtnSpotifyDiscover_Click;
        buttonLayout.Controls.Add(btnSpotifyDiscover, 0, 0);

        // Add selected button (right)
        StyleDockFillButton(btnSpotifyAddSelected, "Add selected", Color.FromArgb(33, 150, 243), isLeftButton: false);
        btnSpotifyAddSelected.Click += BtnSpotifyAddSelected_Click;
        buttonLayout.Controls.Add(btnSpotifyAddSelected, 1, 0);

        spotifyMainLayout.Controls.Add(buttonLayout, 0, rowIndex++);

        // Row 4: Select All Checkbox
        StyleCheckBox(chkSelectAll, "Select All");
        chkSelectAll.Dock = DockStyle.Top;
        chkSelectAll.Margin = new Padding(0, 0, 0, 8);
        chkSelectAll.AutoSize = true;
        chkSelectAll.TabIndex = 4;
        chkSelectAll.CheckedChanged += ChkSelectAll_CheckedChanged;
        spotifyMainLayout.Controls.Add(chkSelectAll, 0, rowIndex++);

        // Row 5: Grid (fills remaining space)
        gridSpotify.Dock = DockStyle.Fill;
        gridSpotify.Margin = new Padding(0);
        gridSpotify.BackgroundColor = Color.White;
        gridSpotify.BorderStyle = BorderStyle.FixedSingle;
        gridSpotify.ColumnHeadersHeight = 46;
        gridSpotify.Font = new Font("Segoe UI", 9F);
        gridSpotify.AllowUserToAddRows = false;
        gridSpotify.AllowUserToDeleteRows = false;
        gridSpotify.AllowUserToResizeRows = false;
        gridSpotify.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        // Allow multiple row selection
        gridSpotify.MultiSelect = true;
        gridSpotify.RowHeadersVisible = false;
        gridSpotify.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridSpotify.TabIndex = 5;

        // Configure grid columns upfront (like Scan screen)
        ConfigureSpotifyGrid();

        // Wire grid events for checkbox / selection synchronization
        gridSpotify.CurrentCellDirtyStateChanged += GridSpotify_CurrentCellDirtyStateChanged;
        gridSpotify.CellValueChanged += GridSpotify_CellValueChanged;
        gridSpotify.SelectionChanged += GridSpotify_SelectionChanged;

        spotifyMainLayout.Controls.Add(gridSpotify, 0, rowIndex++);

        // Create and position floating header checkbox for Select column
        // EnsureHeaderCheckBox is defined in the other partial class file (Form1.Spotify.cs)
        EnsureHeaderCheckBox();

        // Hide the legacy Select All checkbox now that header checkbox is used
        chkSelectAll.Visible = false;

        // Add main layout to panel
        panelSpotify.Controls.Add(spotifyMainLayout);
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
            Width = 60,
            FillWeight = 8,
            ThreeState = false,
            ReadOnly = false
        };
        gridSpotify.Columns.Add(selectCol);

        gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "File",
            HeaderText = "File",
            FillWeight = 15,
            ReadOnly = true
        });

        gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "LocalArtist",
            HeaderText = "Local Artist",
            FillWeight = 18,
            ReadOnly = true
        });

        gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "LocalTitle",
            HeaderText = "Local Title",
            FillWeight = 18,
            ReadOnly = true
        });

        gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "RemoteArtist",
            HeaderText = "Remote Artist",
            FillWeight = 18,
            ReadOnly = true
        });

        gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "RemoteTitle",
            HeaderText = "Remote Title",
            FillWeight = 18,
            ReadOnly = true
        });

        // Status column shows 'Not found' for missing candidates
        gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Status",
            HeaderText = "Status",
            FillWeight = 8,
            ReadOnly = true
        });

        gridSpotify.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "RemoteUri",
            HeaderText = "Remote Uri",
            FillWeight = 5,
            Visible = false, // Hide URI column but keep it for data
            ReadOnly = true
        });

        // Apply grid styling (match Scan screen)
        gridSpotify.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
        gridSpotify.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(50, 50, 50);
        gridSpotify.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        gridSpotify.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 240, 240);

        gridSpotify.DefaultCellStyle.SelectionBackColor = Color.FromArgb(33, 150, 243);
        gridSpotify.DefaultCellStyle.SelectionForeColor = Color.White;
        gridSpotify.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 250);

        // Row height per specification
        gridSpotify.RowTemplate.Height = 32;
    }
}
