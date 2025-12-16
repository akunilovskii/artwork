using Artwork.Win;
using Artwork.Core.Configuration;
using System.Drawing;
using System.Windows.Forms;

namespace Artwork.Win;

partial class Form1
{
 private System.ComponentModel.Container components = null;

 // Remove sidebar and individual nav buttons - replaced by header panels
 private TableLayoutPanel tableLayoutPanelScanButtons;
 private System.Windows.Forms.Panel header;
 private System.Windows.Forms.Panel headerScan;
 private System.Windows.Forms.Panel headerSpotify;
 private System.Windows.Forms.Panel headerSettings;
 private System.Windows.Forms.Label lblHeaderScan;
 private System.Windows.Forms.Label lblHeaderSpotify;
 private System.Windows.Forms.Label lblHeaderSettings;
 private System.Windows.Forms.Button btnSpotifyStart;
 private System.Windows.Forms.NumericUpDown numArtworkSize;
 private System.Windows.Forms.NumericUpDown numJpegQuality;
 private System.Windows.Forms.CheckBox chkEnableSpotify;
 private System.Windows.Forms.TextBox txtSpotifyClientId;
 private System.Windows.Forms.TextBox txtSpotifyClientSecret;
 private System.Windows.Forms.TextBox txtSpotifyRefreshToken;
 private System.Windows.Forms.TextBox txtSpotifyPlaylistId;
 private System.Windows.Forms.TextBox txtSpotifyRedirectUri;
 private System.Windows.Forms.Button btnSaveSettings;
 private System.Windows.Forms.Button btnTestSpotify;
 private System.Windows.Forms.Button btnOpenScanFolder;
 private Panel panelSettings;
 private Panel panelSpotify;
 private Button btnSpotifyAddSelected;
 private Button btnSpotifyDiscover;
 private CheckBox chkSelectAll;
 private DataGridView gridSpotify;
 private SegmentedProgressBar progressSpotify;
 private Label lblSpotifyInfo;
 private ComboBox cmbSpotifyPlaylist;
 private Label lblSpotifyPlaylist;
 private Panel panelScan;
 private TableLayoutPanel tableLayoutPanelScanMain;
 private TableLayoutPanel tableLayoutPanelMain;
 private DataGridView gridScanLog;
 private Button btnScanReportOnly;
 private Button btnScanStart;
 private SegmentedProgressBar progressScan;
 private Label lblScanProgress;
 private Panel content;
 private Panel settingsScrollPanel;
 private TableLayoutPanel tableLayoutPanelSettingsLayout;
 private TableLayoutPanel tableLayoutPanelSettingsButtons;
 private TextBox txtScanPattern;
 private TextBox txtScanAlbum;
 private Label lblScanPattern;
 private Label lblScanAlbum;
 private Label lblMusicFolder;
 private Label lblSpotifyFolder;
 private CheckBox chkKeepExistingAlbum;
 private CheckBox chkKeepExistingFilename;
 private CheckBox chkAlbumArtistVariousArtists;
 private FlowLayoutPanel flowLayoutPanelScanAlbumOptions;
 private TableLayoutPanel tableLayoutPanelScanInputs;
 private System.Windows.Forms.TextBox txtMusicFolder;
 private System.Windows.Forms.TextBox txtSettingsMusicFolder;
 private System.Windows.Forms.TextBox txtSpotifyFolder;

 protected override void Dispose(bool disposing)
 {
 if (disposing && (components != null))
 {
 components.Dispose();
 }
 base.Dispose(disposing);
 }

    private void InitializeComponent()
    {
        header = new Panel();
        headerSettings = new Panel();
        lblHeaderSettings = new Label();
        headerSpotify = new Panel();
        lblHeaderSpotify = new Label();
        headerScan = new Panel();
        lblHeaderScan = new Label();
        btnSpotifyStart = new Button();
        numArtworkSize = new NumericUpDown();
        numJpegQuality = new NumericUpDown();
        chkEnableSpotify = new CheckBox();
        txtSpotifyClientId = new TextBox();
        txtSpotifyClientSecret = new TextBox();
        txtSpotifyRefreshToken = new TextBox();
        txtSpotifyPlaylistId = new TextBox();
        txtSpotifyRedirectUri = new TextBox();
        btnSaveSettings = new Button();
        btnTestSpotify = new Button();
        btnOpenScanFolder = new Button();
        panelSettings = new Panel();
        settingsScrollPanel = new Panel();
        tableLayoutPanelSettingsLayout = new TableLayoutPanel();
        tableLayoutPanelSettingsButtons = new TableLayoutPanel();
        panelSpotify = new Panel();
        btnSpotifyAddSelected = new Button();
        btnSpotifyDiscover = new Button();
        chkSelectAll = new CheckBox();
        gridSpotify = new DataGridView();
        lblSpotifyInfo = new Label();
        cmbSpotifyPlaylist = new ComboBox();
        lblSpotifyPlaylist = new Label();
        lblSpotifyFolder = new Label();
        panelScan = new Panel();
        tableLayoutPanelScanMain = new TableLayoutPanel();
        tableLayoutPanelScanInputs = new TableLayoutPanel();
        lblMusicFolder = new Label();
        txtMusicFolder = new TextBox();
        lblScanPattern = new Label();
        chkKeepExistingFilename = new CheckBox();
        txtScanPattern = new TextBox();
        lblScanAlbum = new Label();
        chkKeepExistingAlbum = new CheckBox();
        txtScanAlbum = new TextBox();
        flowLayoutPanelScanAlbumOptions = new FlowLayoutPanel();
        chkAlbumArtistVariousArtists = new CheckBox();
        tableLayoutPanelScanButtons = new TableLayoutPanel();
        btnScanReportOnly = new Button();
        btnScanStart = new Button();
        lblScanProgress = new Label();
        progressScan = new SegmentedProgressBar();
        gridScanLog = new DataGridView();
        txtSpotifyFolder = new TextBox();
        tableLayoutPanelMain = new TableLayoutPanel();
        content = new Panel();
        header.SuspendLayout();
        headerSettings.SuspendLayout();
        headerSpotify.SuspendLayout();
        headerScan.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)numArtworkSize).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numJpegQuality).BeginInit();
        panelSettings.SuspendLayout();
        panelSpotify.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)gridSpotify).BeginInit();
        panelScan.SuspendLayout();
        tableLayoutPanelScanMain.SuspendLayout();
        tableLayoutPanelScanInputs.SuspendLayout();
        flowLayoutPanelScanAlbumOptions.SuspendLayout();
        tableLayoutPanelScanButtons.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)gridScanLog).BeginInit();
        tableLayoutPanelMain.SuspendLayout();
        content.SuspendLayout();
        SuspendLayout();
        // 
        // header
        // 
        header.BackColor = Color.White;
        header.Controls.Add(headerSettings);
        header.Controls.Add(headerSpotify);
        header.Controls.Add(headerScan);
        header.Dock = DockStyle.Fill;
        header.Location = new Point(0, 0);
        header.Margin = new Padding(0);
        header.Name = "header";
        header.Size = new Size(1950, 100);
        header.TabIndex = 1;
        // 
        // headerSettings
        // 
        headerSettings.BackColor = Color.FromArgb(240, 240, 240);
        headerSettings.Controls.Add(lblHeaderSettings);
        headerSettings.Cursor = Cursors.Hand;
        headerSettings.Dock = DockStyle.Fill;
        headerSettings.Location = new Point(1300, 0);
        headerSettings.Margin = new Padding(0);
        headerSettings.Name = "headerSettings";
        headerSettings.Size = new Size(650, 100);
        headerSettings.TabIndex = 2;
        // 
        // lblHeaderSettings
        // 
        lblHeaderSettings.Dock = DockStyle.Fill;
        lblHeaderSettings.Font = new Font("Segoe UI", 14F);
        lblHeaderSettings.ForeColor = Color.FromArgb(60, 60, 60);
        lblHeaderSettings.Location = new Point(0, 0);
        lblHeaderSettings.Name = "lblHeaderSettings";
        lblHeaderSettings.Size = new Size(650, 100);
        lblHeaderSettings.TabIndex = 0;
        lblHeaderSettings.Text = "Settings";
        lblHeaderSettings.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // headerSpotify
        // 
        headerSpotify.BackColor = Color.FromArgb(240, 240, 240);
        headerSpotify.Controls.Add(lblHeaderSpotify);
        headerSpotify.Cursor = Cursors.Hand;
        headerSpotify.Dock = DockStyle.Left;
        headerSpotify.Location = new Point(650, 0);
        headerSpotify.Margin = new Padding(0);
        headerSpotify.Name = "headerSpotify";
        headerSpotify.Size = new Size(650, 100);
        headerSpotify.TabIndex = 1;
        // 
        // lblHeaderSpotify
        // 
        lblHeaderSpotify.Dock = DockStyle.Fill;
        lblHeaderSpotify.Font = new Font("Segoe UI", 14F);
        lblHeaderSpotify.ForeColor = Color.FromArgb(60, 60, 60);
        lblHeaderSpotify.Location = new Point(0, 0);
        lblHeaderSpotify.Name = "lblHeaderSpotify";
        lblHeaderSpotify.Size = new Size(650, 100);
        lblHeaderSpotify.TabIndex = 0;
        lblHeaderSpotify.Text = "Spotify";
        lblHeaderSpotify.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // headerScan
        // 
        headerScan.BackColor = Color.FromArgb(0, 122, 204);
        headerScan.Controls.Add(lblHeaderScan);
        headerScan.Cursor = Cursors.Hand;
        headerScan.Dock = DockStyle.Left;
        headerScan.Location = new Point(0, 0);
        headerScan.Margin = new Padding(0);
        headerScan.Name = "headerScan";
        headerScan.Size = new Size(650, 100);
        headerScan.TabIndex = 0;
        // 
        // lblHeaderScan
        // 
        lblHeaderScan.Dock = DockStyle.Fill;
        lblHeaderScan.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblHeaderScan.ForeColor = Color.White;
        lblHeaderScan.Location = new Point(0, 0);
        lblHeaderScan.Name = "lblHeaderScan";
        lblHeaderScan.Size = new Size(650, 100);
        lblHeaderScan.TabIndex = 0;
        lblHeaderScan.Text = "Scan";
        lblHeaderScan.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // btnSpotifyStart
        // 
        btnSpotifyStart.BackColor = Color.FromArgb(29, 185, 84);
        btnSpotifyStart.FlatAppearance.BorderSize = 0;
        btnSpotifyStart.FlatStyle = FlatStyle.Flat;
        btnSpotifyStart.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnSpotifyStart.ForeColor = Color.White;
        btnSpotifyStart.Location = new Point(0, 46);
        btnSpotifyStart.Name = "btnSpotifyStart";
        btnSpotifyStart.Size = new Size(120, 34);
        btnSpotifyStart.TabIndex = 0;
        btnSpotifyStart.Text = "Start sync";
        btnSpotifyStart.UseVisualStyleBackColor = false;
        // 
        // numArtworkSize
        // 
        numArtworkSize.Location = new Point(0, 0);
        numArtworkSize.Margin = new Padding(13, 6, 0, 6);
        numArtworkSize.Maximum = new decimal(new int[] { 4096, 0, 0, 0 });
        numArtworkSize.Minimum = new decimal(new int[] { 64, 0, 0, 0 });
        numArtworkSize.Name = "numArtworkSize";
        numArtworkSize.Size = new Size(244, 39);
        numArtworkSize.TabIndex = 2;
        numArtworkSize.Value = new decimal(new int[] { 64, 0, 0, 0 });
        // 
        // numJpegQuality
        // 
        numJpegQuality.Location = new Point(0, 0);
        numJpegQuality.Margin = new Padding(13, 6, 0, 6);
        numJpegQuality.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
        numJpegQuality.Name = "numJpegQuality";
        numJpegQuality.Size = new Size(244, 39);
        numJpegQuality.TabIndex = 3;
        numJpegQuality.Value = new decimal(new int[] { 90, 0, 0, 0 });
        // 
        // chkEnableSpotify
        // 
        chkEnableSpotify.AutoSize = true;
        chkEnableSpotify.Dock = DockStyle.Top;
        chkEnableSpotify.Font = new Font("Segoe UI", 9F);
        chkEnableSpotify.Location = new Point(0, 0);
        chkEnableSpotify.Margin = new Padding(0, 6, 0, 6);
        chkEnableSpotify.Name = "chkEnableSpotify";
        chkEnableSpotify.Size = new Size(362, 36);
        chkEnableSpotify.TabIndex = 5;
        chkEnableSpotify.Text = "Enable Spotify sync";
        chkEnableSpotify.UseVisualStyleBackColor = true;
        // 
        // txtSpotifyClientId
        // 
        txtSpotifyClientId.Dock = DockStyle.Fill;
        txtSpotifyClientId.Font = new Font("Segoe UI", 9F);
        txtSpotifyClientId.Location = new Point(0, 36);
        txtSpotifyClientId.Margin = new Padding(0, 6, 0, 6);
        txtSpotifyClientId.MaximumSize = new Size(4, 39);
        txtSpotifyClientId.Name = "txtSpotifyClientId";
        txtSpotifyClientId.Size = new Size(4, 39);
        txtSpotifyClientId.TabIndex = 6;
        // 
        // txtSpotifyClientSecret
        // 
        txtSpotifyClientSecret.Dock = DockStyle.Fill;
        txtSpotifyClientSecret.Font = new Font("Segoe UI", 9F);
        txtSpotifyClientSecret.Location = new Point(0, 36);
        txtSpotifyClientSecret.Margin = new Padding(0, 6, 0, 6);
        txtSpotifyClientSecret.MaximumSize = new Size(4, 39);
        txtSpotifyClientSecret.Name = "txtSpotifyClientSecret";
        txtSpotifyClientSecret.Size = new Size(4, 39);
        txtSpotifyClientSecret.TabIndex = 7;
        // 
        // txtSpotifyRefreshToken
        // 
        txtSpotifyRefreshToken.Dock = DockStyle.Fill;
        txtSpotifyRefreshToken.Font = new Font("Segoe UI", 9F);
        txtSpotifyRefreshToken.Location = new Point(0, 36);
        txtSpotifyRefreshToken.Margin = new Padding(0, 6, 0, 6);
        txtSpotifyRefreshToken.MaximumSize = new Size(4, 39);
        txtSpotifyRefreshToken.Name = "txtSpotifyRefreshToken";
        txtSpotifyRefreshToken.Size = new Size(4, 39);
        txtSpotifyRefreshToken.TabIndex = 8;
        // 
        // txtSpotifyPlaylistId
        // 
        txtSpotifyPlaylistId.Dock = DockStyle.Fill;
        txtSpotifyPlaylistId.Font = new Font("Segoe UI", 9F);
        txtSpotifyPlaylistId.Location = new Point(0, 36);
        txtSpotifyPlaylistId.Margin = new Padding(0, 6, 0, 6);
        txtSpotifyPlaylistId.MaximumSize = new Size(4, 39);
        txtSpotifyPlaylistId.Name = "txtSpotifyPlaylistId";
        txtSpotifyPlaylistId.Size = new Size(4, 39);
        txtSpotifyPlaylistId.TabIndex = 9;
        // 
        // txtSpotifyRedirectUri
        // 
        txtSpotifyRedirectUri.Dock = DockStyle.Fill;
        txtSpotifyRedirectUri.Font = new Font("Segoe UI", 9F);
        txtSpotifyRedirectUri.Location = new Point(0, 36);
        txtSpotifyRedirectUri.Margin = new Padding(0, 6, 0, 6);
        txtSpotifyRedirectUri.MaximumSize = new Size(4, 39);
        txtSpotifyRedirectUri.Name = "txtSpotifyRedirectUri";
        txtSpotifyRedirectUri.Size = new Size(4, 39);
        txtSpotifyRedirectUri.TabIndex = 10;
        // 
        // btnSaveSettings
        // 
        btnSaveSettings.BackColor = Color.FromArgb(29, 185, 84);
        btnSaveSettings.FlatAppearance.BorderSize = 0;
        btnSaveSettings.FlatStyle = FlatStyle.Flat;
        btnSaveSettings.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnSaveSettings.ForeColor = Color.White;
        btnSaveSettings.Location = new Point(0, 0);
        btnSaveSettings.Margin = new Padding(5);
        btnSaveSettings.Name = "btnSaveSettings";
        btnSaveSettings.Size = new Size(195, 54);
        btnSaveSettings.TabIndex = 11;
        btnSaveSettings.Text = "Save settings";
        btnSaveSettings.UseVisualStyleBackColor = false;
        // 
        // btnTestSpotify
        // 
        btnTestSpotify.BackColor = Color.FromArgb(29, 185, 84);
        btnTestSpotify.FlatAppearance.BorderSize = 0;
        btnTestSpotify.FlatStyle = FlatStyle.Flat;
        btnTestSpotify.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnTestSpotify.ForeColor = Color.White;
        btnTestSpotify.Location = new Point(0, 0);
        btnTestSpotify.Margin = new Padding(5);
        btnTestSpotify.Name = "btnTestSpotify";
        btnTestSpotify.Size = new Size(195, 54);
        btnTestSpotify.TabIndex = 12;
        btnTestSpotify.Text = "Test Spotify";
        btnTestSpotify.UseVisualStyleBackColor = false;
        // 
        // btnOpenScanFolder
        // 
        btnOpenScanFolder.Location = new Point(0, 0);
        btnOpenScanFolder.Margin = new Padding(5);
        btnOpenScanFolder.Name = "btnOpenScanFolder";
        btnOpenScanFolder.Size = new Size(195, 54);
        btnOpenScanFolder.TabIndex = 13;
        btnOpenScanFolder.Text = "Open scan folder";
        btnOpenScanFolder.UseVisualStyleBackColor = true;
        // 
        // panelSettings
        // 
        panelSettings.AutoScroll = true;
        panelSettings.BackColor = Color.White;
        panelSettings.BorderStyle = BorderStyle.FixedSingle;
        panelSettings.Controls.Add(settingsScrollPanel);
        panelSettings.Dock = DockStyle.Fill;
        panelSettings.Location = new Point(0, 100);
        panelSettings.Margin = new Padding(0);
        panelSettings.Name = "panelSettings";
        panelSettings.Padding = new Padding(24);
        panelSettings.Size = new Size(1950, 1140);
        panelSettings.TabIndex = 4;
        panelSettings.Visible = false;
        // 
        // settingsScrollPanel
        // 
        settingsScrollPanel.AutoScroll = true;
        settingsScrollPanel.BackColor = Color.White;
        settingsScrollPanel.Dock = DockStyle.Fill;
        settingsScrollPanel.Location = new Point(24, 24);
        settingsScrollPanel.Margin = new Padding(0);
        settingsScrollPanel.Name = "settingsScrollPanel";
        settingsScrollPanel.Size = new Size(1900, 1090);
        settingsScrollPanel.TabIndex = 0;
        // 
        // tableLayoutPanelSettingsLayout
        // 
        tableLayoutPanelSettingsLayout.ColumnCount = 1;
        tableLayoutPanelSettingsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tableLayoutPanelSettingsLayout.Dock = DockStyle.Fill;
        tableLayoutPanelSettingsLayout.Location = new Point(0, 0);
        tableLayoutPanelSettingsLayout.Margin = new Padding(0);
        tableLayoutPanelSettingsLayout.Name = "tableLayoutPanelSettingsLayout";
        tableLayoutPanelSettingsLayout.RowCount = 2;
        tableLayoutPanelSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F));
        tableLayoutPanelSettingsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tableLayoutPanelSettingsLayout.Size = new Size(1200, 800);
        tableLayoutPanelSettingsLayout.TabIndex = 0;
        // 
        // tableLayoutPanelSettingsButtons
        // 
        tableLayoutPanelSettingsButtons.Location = new Point(0, 0);
        tableLayoutPanelSettingsButtons.Name = "tableLayoutPanelSettingsButtons";
        tableLayoutPanelSettingsButtons.Size = new Size(200, 100);
        tableLayoutPanelSettingsButtons.TabIndex = 0;
        // 
        // panelSpotify
        // 
        panelSpotify.BackColor = Color.White;
        panelSpotify.BorderStyle = BorderStyle.FixedSingle;
        panelSpotify.Controls.Add(btnSpotifyAddSelected);
        panelSpotify.Controls.Add(btnSpotifyDiscover);
        panelSpotify.Controls.Add(chkSelectAll);
        panelSpotify.Controls.Add(gridSpotify);
        panelSpotify.Controls.Add(lblSpotifyInfo);
        panelSpotify.Controls.Add(cmbSpotifyPlaylist);
        panelSpotify.Controls.Add(lblSpotifyPlaylist);
        panelSpotify.Dock = DockStyle.Fill;
        panelSpotify.Location = new Point(0, 1240);
        panelSpotify.Margin = new Padding(0);
        panelSpotify.Name = "panelSpotify";
        panelSpotify.Padding = new Padding(24);
        panelSpotify.Size = new Size(1950, 20);
        panelSpotify.TabIndex = 0;
        panelSpotify.Visible = false;
        // 
        // btnSpotifyAddSelected
        // 
        btnSpotifyAddSelected.BackColor = Color.FromArgb(29, 185, 84);
        btnSpotifyAddSelected.FlatAppearance.BorderSize = 0;
        btnSpotifyAddSelected.FlatStyle = FlatStyle.Flat;
        btnSpotifyAddSelected.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnSpotifyAddSelected.ForeColor = Color.White;
        btnSpotifyAddSelected.Location = new Point(0, 0);
        btnSpotifyAddSelected.Margin = new Padding(5);
        btnSpotifyAddSelected.Name = "btnSpotifyAddSelected";
        btnSpotifyAddSelected.Size = new Size(195, 54);
        btnSpotifyAddSelected.TabIndex = 0;
        btnSpotifyAddSelected.Text = "Add selected";
        btnSpotifyAddSelected.UseVisualStyleBackColor = false;
        // 
        // btnSpotifyDiscover
        // 
        btnSpotifyDiscover.BackColor = Color.FromArgb(29, 185, 84);
        btnSpotifyDiscover.FlatAppearance.BorderSize = 0;
        btnSpotifyDiscover.FlatStyle = FlatStyle.Flat;
        btnSpotifyDiscover.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnSpotifyDiscover.ForeColor = Color.White;
        btnSpotifyDiscover.Location = new Point(0, 0);
        btnSpotifyDiscover.Margin = new Padding(5);
        btnSpotifyDiscover.Name = "btnSpotifyDiscover";
        btnSpotifyDiscover.Size = new Size(195, 54);
        btnSpotifyDiscover.TabIndex = 1;
        btnSpotifyDiscover.Text = "Discover";
        btnSpotifyDiscover.UseVisualStyleBackColor = false;
        // 
        // chkSelectAll
        // 
        chkSelectAll.AutoSize = true;
        chkSelectAll.Dock = DockStyle.Top;
        chkSelectAll.Font = new Font("Segoe UI", 9F);
        chkSelectAll.Location = new Point(24, 104);
        chkSelectAll.Margin = new Padding(0, 6, 0, 6);
        chkSelectAll.Name = "chkSelectAll";
        chkSelectAll.Size = new Size(1900, 36);
        chkSelectAll.TabIndex = 2;
        chkSelectAll.Text = "Select all";
        chkSelectAll.UseVisualStyleBackColor = true;
        // 
        // gridSpotify
        // 
        gridSpotify.AllowUserToAddRows = false;
        gridSpotify.AllowUserToDeleteRows = false;
        gridSpotify.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        gridSpotify.Dock = DockStyle.Fill;
        gridSpotify.Location = new Point(24, 104);
        gridSpotify.Margin = new Padding(5);
        gridSpotify.Name = "gridSpotify";
        gridSpotify.ReadOnly = true;
        gridSpotify.RowHeadersWidth = 51;
        gridSpotify.RowTemplate.Height = 24;
        gridSpotify.Size = new Size(1900, 0);
        gridSpotify.TabIndex = 3;
        // 
        // lblSpotifyInfo
        // 
        lblSpotifyInfo.Dock = DockStyle.Fill;
        lblSpotifyInfo.Font = new Font("Segoe UI", 9F);
        lblSpotifyInfo.ForeColor = Color.FromArgb(33, 33, 33);
        lblSpotifyInfo.Location = new Point(24, 104);
        lblSpotifyInfo.Margin = new Padding(5, 0, 5, 0);
        lblSpotifyInfo.Name = "lblSpotifyInfo";
        lblSpotifyInfo.Padding = new Padding(13, 0, 0, 0);
        lblSpotifyInfo.Size = new Size(1900, 0);
        lblSpotifyInfo.TabIndex = 5;
        lblSpotifyInfo.Text = "Info: ";
        // 
        // cmbSpotifyPlaylist
        // 
        cmbSpotifyPlaylist.Dock = DockStyle.Top;
        cmbSpotifyPlaylist.Font = new Font("Segoe UI", 9F);
        cmbSpotifyPlaylist.FormattingEnabled = true;
        cmbSpotifyPlaylist.Location = new Point(24, 64);
        cmbSpotifyPlaylist.Margin = new Padding(0);
        cmbSpotifyPlaylist.Name = "cmbSpotifyPlaylist";
        cmbSpotifyPlaylist.Size = new Size(1900, 40);
        cmbSpotifyPlaylist.TabIndex = 6;
        // 
        // lblSpotifyPlaylist
        // 
        lblSpotifyPlaylist.Dock = DockStyle.Top;
        lblSpotifyPlaylist.Font = new Font("Segoe UI", 9F);
        lblSpotifyPlaylist.ForeColor = Color.FromArgb(33, 33, 33);
        lblSpotifyPlaylist.Location = new Point(24, 24);
        lblSpotifyPlaylist.Margin = new Padding(5, 0, 5, 0);
        lblSpotifyPlaylist.Name = "lblSpotifyPlaylist";
        lblSpotifyPlaylist.Size = new Size(1900, 40);
        lblSpotifyPlaylist.TabIndex = 7;
        lblSpotifyPlaylist.Text = "Playlist:";
        // 
        // lblSpotifyFolder
        // 
        lblSpotifyFolder.Location = new Point(0, 0);
        lblSpotifyFolder.Name = "lblSpotifyFolder";
        lblSpotifyFolder.Size = new Size(100, 23);
        lblSpotifyFolder.TabIndex = 0;
        // 
        // panelScan
        // 
        panelScan.BackColor = Color.White;
        panelScan.BorderStyle = BorderStyle.FixedSingle;
        panelScan.Controls.Add(tableLayoutPanelScanMain);
        panelScan.Dock = DockStyle.Fill;
        panelScan.Location = new Point(0, 1260);
        panelScan.Margin = new Padding(0);
        panelScan.Name = "panelScan";
        panelScan.Padding = new Padding(24);
        panelScan.Size = new Size(1950, 20);
        panelScan.TabIndex = 2;
        // 
        // tableLayoutPanelScanMain
        // 
        tableLayoutPanelScanMain.ColumnCount = 1;
        tableLayoutPanelScanMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tableLayoutPanelScanMain.Controls.Add(tableLayoutPanelScanInputs, 0, 0);
        tableLayoutPanelScanMain.Controls.Add(tableLayoutPanelScanButtons, 0, 1);
        tableLayoutPanelScanMain.Controls.Add(lblScanProgress, 0, 2);
        tableLayoutPanelScanMain.Controls.Add(progressScan, 0, 3);
        tableLayoutPanelScanMain.Controls.Add(gridScanLog, 0, 4);
        tableLayoutPanelScanMain.Dock = DockStyle.Fill;
        tableLayoutPanelScanMain.Location = new Point(24, 24);
        tableLayoutPanelScanMain.Margin = new Padding(0);
        tableLayoutPanelScanMain.Name = "tableLayoutPanelScanMain";
        tableLayoutPanelScanMain.RowCount = 5;
        tableLayoutPanelScanMain.RowStyles.Add(new RowStyle());
        tableLayoutPanelScanMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
        tableLayoutPanelScanMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
        tableLayoutPanelScanMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
        tableLayoutPanelScanMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tableLayoutPanelScanMain.Size = new Size(1900, 0);
        tableLayoutPanelScanMain.TabIndex = 0;
        // 
        // tableLayoutPanelScanInputs
        // 
        tableLayoutPanelScanInputs.AutoSize = true;
        tableLayoutPanelScanInputs.ColumnCount = 6;
        tableLayoutPanelScanInputs.ColumnStyles.Add(new ColumnStyle());
        tableLayoutPanelScanInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tableLayoutPanelScanInputs.ColumnStyles.Add(new ColumnStyle());
        tableLayoutPanelScanInputs.ColumnStyles.Add(new ColumnStyle());
        tableLayoutPanelScanInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tableLayoutPanelScanInputs.ColumnStyles.Add(new ColumnStyle());
        tableLayoutPanelScanInputs.Controls.Add(lblMusicFolder, 0, 0);
        tableLayoutPanelScanInputs.Controls.Add(txtMusicFolder, 1, 0);
        tableLayoutPanelScanInputs.Controls.Add(chkAlbumArtistVariousArtists, 5, 0);
        tableLayoutPanelScanInputs.Controls.Add(lblScanPattern, 0, 1);
        tableLayoutPanelScanInputs.Controls.Add(txtScanPattern, 1, 1);
        tableLayoutPanelScanInputs.Controls.Add(chkKeepExistingFilename, 2, 1);
        tableLayoutPanelScanInputs.Controls.Add(lblScanAlbum, 3, 1);
        tableLayoutPanelScanInputs.Controls.Add(txtScanAlbum, 4, 1);
        tableLayoutPanelScanInputs.Controls.Add(flowLayoutPanelScanAlbumOptions, 5, 1);
        tableLayoutPanelScanInputs.Dock = DockStyle.Top;
        tableLayoutPanelScanInputs.Location = new Point(0, 0);
        tableLayoutPanelScanInputs.Margin = new Padding(0);
        tableLayoutPanelScanInputs.Name = "tableLayoutPanelScanInputs";
        tableLayoutPanelScanInputs.Padding = new Padding(24, 24, 24, 0);
        tableLayoutPanelScanInputs.RowCount = 2;
        tableLayoutPanelScanInputs.RowStyles.Add(new RowStyle());
        tableLayoutPanelScanInputs.RowStyles.Add(new RowStyle());
        tableLayoutPanelScanInputs.Size = new Size(1900, 132);
        tableLayoutPanelScanInputs.TabIndex = 0;
        // 
        // lblMusicFolder
        // 
        lblMusicFolder.Anchor = AnchorStyles.Left;
        lblMusicFolder.AutoSize = true;
        lblMusicFolder.Font = new Font("Segoe UI", 10F);
        lblMusicFolder.ForeColor = Color.FromArgb(60, 60, 60);
        lblMusicFolder.Location = new Point(24, 32);
        lblMusicFolder.Margin = new Padding(0, 8, 16, 8);
        lblMusicFolder.Name = "lblMusicFolder";
        lblMusicFolder.Size = new Size(169, 37);
        lblMusicFolder.TabIndex = 0;
        lblMusicFolder.Text = "Music folder:";
        lblMusicFolder.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtMusicFolder
        // 
        tableLayoutPanelScanInputs.SetColumnSpan(txtMusicFolder, 4);
        txtMusicFolder.Dock = DockStyle.Fill;
        txtMusicFolder.Font = new Font("Segoe UI", 9F);
        txtMusicFolder.Location = new Point(263, 32);
        txtMusicFolder.Margin = new Padding(0, 8, 0, 8);
        txtMusicFolder.MaximumSize = new Size(0, 32);
        txtMusicFolder.Name = "txtMusicFolder";
        txtMusicFolder.Size = new Size(1613, 32);
        txtMusicFolder.TabIndex = 0;
        // 
        // lblScanPattern
        // 
        lblScanPattern.Anchor = AnchorStyles.Left;
        lblScanPattern.AutoSize = true;
        lblScanPattern.Font = new Font("Segoe UI", 10F);
        lblScanPattern.ForeColor = Color.FromArgb(60, 60, 60);
        lblScanPattern.Location = new Point(24, 86);
        lblScanPattern.Margin = new Padding(0, 8, 16, 8);
        lblScanPattern.Name = "lblScanPattern";
        lblScanPattern.Size = new Size(223, 37);
        lblScanPattern.TabIndex = 1;
        lblScanPattern.Text = "Filename pattern:";
        lblScanPattern.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // chkKeepExistingFilename
        // 
        chkKeepExistingFilename.Anchor = AnchorStyles.Left;
        chkKeepExistingFilename.AutoSize = true;
        chkKeepExistingFilename.Font = new Font("Segoe UI", 9F);
        chkKeepExistingFilename.ForeColor = Color.FromArgb(60, 60, 60);
        chkKeepExistingFilename.Location = new Point(1587, 86);
        chkKeepExistingFilename.Margin = new Padding(16, 8, 0, 8);
        chkKeepExistingFilename.Name = "chkKeepExistingFilename";
        chkKeepExistingFilename.Size = new Size(289, 36);
        chkKeepExistingFilename.TabIndex = 2;
        chkKeepExistingFilename.Text = "Keep existing filename";
        chkKeepExistingFilename.UseVisualStyleBackColor = true;
        // 
        // txtScanPattern
        // 
        txtScanPattern.Dock = DockStyle.Fill;
        txtScanPattern.Font = new Font("Segoe UI", 9F);
        txtScanPattern.Location = new Point(263, 85);
        txtScanPattern.Margin = new Padding(0, 8, 0, 8);
        txtScanPattern.MaximumSize = new Size(0, 32);
        txtScanPattern.Name = "txtScanPattern";
        txtScanPattern.Size = new Size(1308, 32);
        txtScanPattern.TabIndex = 3;
        // 
        // lblScanAlbum
        // 
        lblScanAlbum.Anchor = AnchorStyles.Left;
        lblScanAlbum.AutoSize = true;
        lblScanAlbum.Font = new Font("Segoe UI", 10F);
        lblScanAlbum.ForeColor = Color.FromArgb(60, 60, 60);
        lblScanAlbum.Location = new Point(24, 141);
        lblScanAlbum.Margin = new Padding(0, 8, 16, 8);
        lblScanAlbum.Name = "lblScanAlbum";
        lblScanAlbum.Size = new Size(174, 37);
        lblScanAlbum.TabIndex = 3;
        lblScanAlbum.Text = "Album name:";
        lblScanAlbum.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtScanAlbum
        // 
        txtScanAlbum.Dock = DockStyle.Fill;
        txtScanAlbum.Font = new Font("Segoe UI", 9F);
        txtScanAlbum.Location = new Point(263, 140);
        txtScanAlbum.Margin = new Padding(0, 8, 0, 8);
        txtScanAlbum.MaximumSize = new Size(0, 32);
        txtScanAlbum.Name = "txtScanAlbum";
        txtScanAlbum.Size = new Size(1308, 32);
        txtScanAlbum.TabIndex = 4;
        // 
        // flowLayoutPanelScanAlbumOptions
        // 
        flowLayoutPanelScanAlbumOptions.Anchor = AnchorStyles.Left;
        flowLayoutPanelScanAlbumOptions.AutoSize = true;
        flowLayoutPanelScanAlbumOptions.FlowDirection = FlowDirection.LeftToRight;
        flowLayoutPanelScanAlbumOptions.Location = new Point(1587, 141);
        flowLayoutPanelScanAlbumOptions.Margin = new Padding(16, 8, 0, 8);
        flowLayoutPanelScanAlbumOptions.Name = "flowLayoutPanelScanAlbumOptions";
        flowLayoutPanelScanAlbumOptions.Size = new Size(579, 36);
        flowLayoutPanelScanAlbumOptions.TabIndex = 5;
        flowLayoutPanelScanAlbumOptions.WrapContents = false;
        flowLayoutPanelScanAlbumOptions.Controls.Add(chkKeepExistingAlbum);
        // 
        // chkKeepExistingAlbum
        // 
        chkKeepExistingAlbum.AutoSize = true;
        chkKeepExistingAlbum.Font = new Font("Segoe UI", 9F);
        chkKeepExistingAlbum.ForeColor = Color.FromArgb(60, 60, 60);
        chkKeepExistingAlbum.Margin = new Padding(0, 0, 16, 0);
        chkKeepExistingAlbum.Name = "chkKeepExistingAlbum";
        chkKeepExistingAlbum.Size = new Size(330, 36);
        chkKeepExistingAlbum.TabIndex = 0;
        chkKeepExistingAlbum.Text = "Keep existing album name";
        chkKeepExistingAlbum.UseVisualStyleBackColor = true;
        // 
        // chkAlbumArtistVariousArtists
        // 
        chkAlbumArtistVariousArtists.AutoSize = true;
        chkAlbumArtistVariousArtists.Anchor = AnchorStyles.Left;
        chkAlbumArtistVariousArtists.Font = new Font("Segoe UI", 9F);
        chkAlbumArtistVariousArtists.ForeColor = Color.FromArgb(60, 60, 60);
        chkAlbumArtistVariousArtists.Margin = new Padding(16, 8, 0, 8);
        chkAlbumArtistVariousArtists.Name = "chkAlbumArtistVariousArtists";
        chkAlbumArtistVariousArtists.Size = new Size(233, 36);
        chkAlbumArtistVariousArtists.TabIndex = 1;
        chkAlbumArtistVariousArtists.Text = "AlbumArtist: Various Artists";
        chkAlbumArtistVariousArtists.UseVisualStyleBackColor = true;
        // 
        // tableLayoutPanelScanButtons
        // 
        tableLayoutPanelScanButtons.ColumnCount = 2;
        tableLayoutPanelScanButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tableLayoutPanelScanButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tableLayoutPanelScanButtons.Controls.Add(btnScanReportOnly, 0, 0);
        tableLayoutPanelScanButtons.Controls.Add(btnScanStart, 1, 0);
        tableLayoutPanelScanButtons.Dock = DockStyle.Fill;
        tableLayoutPanelScanButtons.Location = new Point(0, 203);
        tableLayoutPanelScanButtons.Margin = new Padding(0, 16, 0, 0);
        tableLayoutPanelScanButtons.Name = "tableLayoutPanelScanButtons";
        tableLayoutPanelScanButtons.Padding = new Padding(24, 0, 24, 0);
        tableLayoutPanelScanButtons.RowCount = 1;
        tableLayoutPanelScanButtons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tableLayoutPanelScanButtons.Size = new Size(1900, 60);
        tableLayoutPanelScanButtons.TabIndex = 1;
        // 
        // btnScanReportOnly
        // 
        btnScanReportOnly.BackColor = Color.FromArgb(33, 150, 243);
        btnScanReportOnly.Dock = DockStyle.Fill;
        btnScanReportOnly.FlatAppearance.BorderSize = 0;
        btnScanReportOnly.FlatStyle = FlatStyle.Flat;
        btnScanReportOnly.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnScanReportOnly.ForeColor = Color.White;
        btnScanReportOnly.Location = new Point(24, 8);
        btnScanReportOnly.Margin = new Padding(0, 8, 6, 8);
        btnScanReportOnly.Name = "btnScanReportOnly";
        btnScanReportOnly.Size = new Size(920, 44);
        btnScanReportOnly.TabIndex = 0;
        btnScanReportOnly.Text = "Report Only";
        btnScanReportOnly.UseVisualStyleBackColor = false;
        // 
        // btnScanStart
        // 
        btnScanStart.BackColor = Color.FromArgb(103, 58, 183);
        btnScanStart.Dock = DockStyle.Fill;
        btnScanStart.FlatAppearance.BorderSize = 0;
        btnScanStart.FlatStyle = FlatStyle.Flat;
        btnScanStart.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnScanStart.ForeColor = Color.White;
        btnScanStart.Location = new Point(956, 8);
        btnScanStart.Margin = new Padding(6, 8, 0, 8);
        btnScanStart.Name = "btnScanStart";
        btnScanStart.Size = new Size(920, 44);
        btnScanStart.TabIndex = 1;
        btnScanStart.Text = "Scan + Embed";
        btnScanStart.UseVisualStyleBackColor = false;
        // 
        // lblScanProgress
        // 
        lblScanProgress.AutoEllipsis = true;
        lblScanProgress.Dock = DockStyle.Fill;
        lblScanProgress.Font = new Font("Segoe UI", 9F);
        lblScanProgress.ForeColor = Color.FromArgb(60, 60, 60);
        lblScanProgress.Location = new Point(24, 263);
        lblScanProgress.Margin = new Padding(24, 0, 24, 0);
        lblScanProgress.MaximumSize = new Size(0, 39);
        lblScanProgress.MinimumSize = new Size(0, 39);
        lblScanProgress.Name = "lblScanProgress";
        lblScanProgress.Size = new Size(1852, 39);
        lblScanProgress.TabIndex = 2;
        lblScanProgress.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // progressScan
        // 
        progressScan.Dock = DockStyle.Fill;
        progressScan.Location = new Point(24, 302);
        progressScan.Margin = new Padding(24, 0, 24, 0);
        progressScan.Name = "progressScan";
        progressScan.Size = new Size(1852, 39);
        progressScan.TabIndex = 3;
        // 
        // gridScanLog
        // 
        gridScanLog.AllowUserToAddRows = false;
        gridScanLog.AllowUserToDeleteRows = false;
        gridScanLog.AllowUserToResizeRows = false;
        gridScanLog.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        gridScanLog.BackgroundColor = Color.White;
        gridScanLog.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        gridScanLog.Dock = DockStyle.Fill;
        gridScanLog.Location = new Point(24, 357);
        gridScanLog.Margin = new Padding(24, 16, 24, 24);
        gridScanLog.MultiSelect = false;
        gridScanLog.Name = "gridScanLog";
        gridScanLog.ReadOnly = true;
        gridScanLog.RowHeadersVisible = false;
        gridScanLog.RowHeadersWidth = 51;
        gridScanLog.RowTemplate.Height = 32;
        gridScanLog.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridScanLog.Size = new Size(1852, 1);
        gridScanLog.TabIndex = 4;
        // 
        // txtSpotifyFolder
        // 
        txtSpotifyFolder.Location = new Point(0, 0);
        txtSpotifyFolder.Name = "txtSpotifyFolder";
        txtSpotifyFolder.Size = new Size(100, 39);
        txtSpotifyFolder.TabIndex = 0;
        // 
        // tableLayoutPanelMain
        // 
        tableLayoutPanelMain.ColumnCount = 1;
        tableLayoutPanelMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tableLayoutPanelMain.Controls.Add(header, 0, 0);
        tableLayoutPanelMain.Controls.Add(panelScan, 0, 1);
        tableLayoutPanelMain.Controls.Add(panelSpotify, 0, 1);
        tableLayoutPanelMain.Controls.Add(panelSettings, 0, 1);
        tableLayoutPanelMain.Dock = DockStyle.Fill;
        tableLayoutPanelMain.Location = new Point(0, 0);
        tableLayoutPanelMain.Margin = new Padding(0);
        tableLayoutPanelMain.Name = "tableLayoutPanelMain";
        tableLayoutPanelMain.RowCount = 2;
        tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
        tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        tableLayoutPanelMain.Size = new Size(1950, 1280);
        tableLayoutPanelMain.TabIndex = 0;
        // 
        // content
        // 
        content.Controls.Add(tableLayoutPanelMain);
        content.Dock = DockStyle.Fill;
        content.Location = new Point(0, 0);
        content.Margin = new Padding(5);
        content.Name = "content";
        content.Size = new Size(1950, 1280);
        content.TabIndex = 0;
        // 
        // Form1
        // 
        AutoScaleDimensions = new SizeF(13F, 32F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1950, 1280);
        Controls.Add(content);
        Margin = new Padding(5);
        Name = "Form1";
        Text = "Artwork Scanner";
        Load += Form1_Load;
        header.ResumeLayout(false);
        headerSettings.ResumeLayout(false);
        headerSpotify.ResumeLayout(false);
        headerScan.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)numArtworkSize).EndInit();
        ((System.ComponentModel.ISupportInitialize)numJpegQuality).EndInit();
        panelSettings.ResumeLayout(false);
        panelSpotify.ResumeLayout(false);
        panelSpotify.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)gridSpotify).EndInit();
        panelScan.ResumeLayout(false);
        tableLayoutPanelScanMain.ResumeLayout(false);
        tableLayoutPanelScanMain.PerformLayout();
        tableLayoutPanelScanInputs.ResumeLayout(false);
        tableLayoutPanelScanInputs.PerformLayout();
        tableLayoutPanelScanButtons.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)gridScanLog).EndInit();
        tableLayoutPanelMain.ResumeLayout(false);
        content.ResumeLayout(false);
        flowLayoutPanelScanAlbumOptions.ResumeLayout(false);
        flowLayoutPanelScanAlbumOptions.PerformLayout();
        ResumeLayout(false);
    }
}
