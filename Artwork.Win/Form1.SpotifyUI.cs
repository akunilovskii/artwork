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
        gridSpotify.MultiSelect = false;
        gridSpotify.RowHeadersVisible = false;
        gridSpotify.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridSpotify.TabIndex = 5;
        spotifyMainLayout.Controls.Add(gridSpotify, 0, rowIndex++);

        // Add main layout to panel
        panelSpotify.Controls.Add(spotifyMainLayout);
    }
}
