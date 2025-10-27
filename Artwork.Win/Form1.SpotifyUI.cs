using System.Drawing;
using System.Windows.Forms;

namespace Artwork.Win;

public partial class Form1
{
    private void BuildSpotifyUI()
    {
        // Match Scan screen approach: Add left padding manually to X coordinates
    // Panel has Padding(24), so controls must start at X=24 (not X=0!)
        // Content width = 1054 - 48 = 1006px
      // Control positioning: X=24, width=1006px
 
        const int leftPadding = 24; // Match panelSpotify.Padding.Left
      const int contentWidth = 1006; // Panel width (1054) - total padding (48)
 
panelSpotify.Controls.Clear();

        // Info Label - positioned with left padding
    lblSpotifyInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSpotifyInfo.AutoSize = true;
        lblSpotifyInfo.Location = new Point(leftPadding, 0); // X=24 for left padding
        lblSpotifyInfo.Font = new Font("Segoe UI", 10F);
        lblSpotifyInfo.ForeColor = Color.FromArgb(60, 60, 60);
        lblSpotifyInfo.Margin = new Padding(0, 0, 0, 8);
    lblSpotifyInfo.Padding = new Padding(0);
        lblSpotifyInfo.Text = "Discover candidates, then add selected to playlist.";
      lblSpotifyInfo.TabIndex = 0;
  panelSpotify.Controls.Add(lblSpotifyInfo);

    // Playlist Label
        lblSpotifyPlaylist.AutoSize = true;
        lblSpotifyPlaylist.Font = new Font("Segoe UI", 9F);
lblSpotifyPlaylist.ForeColor = Color.FromArgb(33, 33, 33);
     lblSpotifyPlaylist.Location = new Point(leftPadding, 40);
        lblSpotifyPlaylist.Text = "Target playlist:";
 lblSpotifyPlaylist.TabIndex = 1;
        panelSpotify.Controls.Add(lblSpotifyPlaylist);

        // Playlist ComboBox (dropdown)
        cmbSpotifyPlaylist.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    cmbSpotifyPlaylist.Font = new Font("Segoe UI", 9F);
  cmbSpotifyPlaylist.Location = new Point(leftPadding + 120, 37);
  cmbSpotifyPlaylist.Size = new Size(400, 39);
        cmbSpotifyPlaylist.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbSpotifyPlaylist.TabIndex = 2;
  cmbSpotifyPlaylist.SelectedIndexChanged += CmbSpotifyPlaylist_SelectedIndexChanged;
        // Will be populated by LoadSpotifyPlaylistsAsync
cmbSpotifyPlaylist.Items.Add("Loading playlists...");
      cmbSpotifyPlaylist.SelectedIndex = 0;
        panelSpotify.Controls.Add(cmbSpotifyPlaylist);

    // Progress Bar - positioned with left padding, matches button width
        progressSpotify.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
 progressSpotify.Location = new Point(leftPadding, 90); // Adjusted for playlist dropdown
   progressSpotify.Size = new Size(contentWidth, 39);
        progressSpotify.TabIndex = 3;
        panelSpotify.Controls.Add(progressSpotify);

  // Button TableLayoutPanel - positioned with left padding
  var buttonLayoutPanel = new TableLayoutPanel
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
   Location = new Point(leftPadding, 145), // Adjusted for playlist dropdown
            Size = new Size(contentWidth, 60),
            ColumnCount = 2,
      RowCount = 1,
    Margin = new Padding(0)
        };

        buttonLayoutPanel.ColumnStyles.Clear();
        buttonLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
      buttonLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

     buttonLayoutPanel.RowStyles.Clear();
        buttonLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));

        // Discover button (left)
StyleDockFillButton(btnSpotifyDiscover, "Discover", Color.FromArgb(103, 58, 183), isLeftButton: true);
        btnSpotifyDiscover.Click += BtnSpotifyDiscover_Click;

        // Add selected button (right)
        StyleDockFillButton(btnSpotifyAddSelected, "Add selected", Color.FromArgb(33, 150, 243), isLeftButton: false);
        btnSpotifyAddSelected.Click += BtnSpotifyAddSelected_Click;

        buttonLayoutPanel.Controls.Add(btnSpotifyDiscover, 0, 0);
        buttonLayoutPanel.Controls.Add(btnSpotifyAddSelected, 1, 0);

   panelSpotify.Controls.Add(buttonLayoutPanel);

        // Select All Checkbox - positioned with left padding
  StyleCheckBox(chkSelectAll, "Select All");
      chkSelectAll.Dock = DockStyle.None; // Override the Dock.Left from StyleCheckBox
  chkSelectAll.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        chkSelectAll.Location = new Point(leftPadding, 221); // Adjusted for playlist dropdown
        chkSelectAll.AutoSize = true;
        chkSelectAll.TabIndex = 4;
        panelSpotify.Controls.Add(chkSelectAll);

        // Grid - positioned with left padding, fills remaining space
        gridSpotify.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        gridSpotify.Location = new Point(leftPadding, 265); // Adjusted for playlist dropdown
        gridSpotify.Size = new Size(contentWidth, 546); // Adjusted height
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
 panelSpotify.Controls.Add(gridSpotify);
    }
}
