using System.Runtime.InteropServices;
using System.Text.Json;

namespace Artwork.Win;

public partial class Form1 : Form
{
    private readonly IServiceProvider _services;
    private readonly JsonSerializerOptions _writeOptions;
    private bool _settingsUiInitialized;
    private bool _directoryValid;
    private bool _spotifyPlaylistsLoaded = false;

    // Debounce timers for auto-save functionality
    private readonly System.Windows.Forms.Timer _patternDebounceTimer = new() { Interval = 3000 };
    private readonly System.Windows.Forms.Timer _albumDebounceTimer = new() { Interval = 3000 };

    // Helper class to store playlist ID and name
    private class PlaylistItem
    {
        public string Id { get; }
        public string Name { get; }

        public PlaylistItem(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public override string ToString() => Name;
    }

    // Temporary in-memory cache of the last full-scan results (all tracks)
    private class ScanResult
    {
        public string FilePath { get; set; } = string.Empty;
        public string Artist { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public bool NeedsWork { get; set; }
    }

    // Holds results from the last PerformFullScanAsync run. Discover will reuse this when available.
    private readonly List<ScanResult> _lastScanResults = new();

    public Form1(IServiceProvider services, JsonSerializerOptions serializeOptions)
    {
        _services = services;
        _writeOptions = serializeOptions;
        InitializeComponent();

        // Make the music folder text box act like a clickable label
        txtMusicFolder.ReadOnly = true;
        txtMusicFolder.BorderStyle = BorderStyle.FixedSingle;
        txtMusicFolder.Cursor = Cursors.Hand;
        txtMusicFolder.Click += BtnOpenScanFolder_Click;

        // Build the settings UI layout after InitializeComponent
        BuildHardcodedSettingsUI();

        // Defer building the Spotify UI until Load to ensure handle creation
        Load += Form1_Load;

        // Apply centralized styling for Scan buttons
        ApplyScanButtonStyles();

        // Configure the scan log DataGridView (already created by InitializeComponent)
        ConfigureScanGrid();

        // Setup debounce timers for Pattern and Album textboxes
        _patternDebounceTimer.Tick += (s, e) =>
        {
            _patternDebounceTimer.Stop();
            if (_isBindingSettings) return;
            try
            {
                var settings = BuildSettingsFromUi();
                PersistSettings(settings);
            }
            catch { /* Silent fail for auto-save */ }
        };

        _albumDebounceTimer.Tick += (s, e) =>
        {
            _albumDebounceTimer.Stop();
            if (_isBindingSettings) return;
            try
            {
                var settings = BuildSettingsFromUi();
                PersistSettings(settings);
            }
            catch { /* Silent fail for auto-save */ }
        };

        // Wire up TextChanged events for auto-save
        txtScanPattern.TextChanged += TxtScanPattern_TextChanged;
        txtScanAlbum.TextChanged += TxtScanAlbum_TextChanged;

        // Wire up CheckedChanged events for auto-save
        chkKeepExistingFilename.CheckedChanged += (s, e) =>
        {
            if (_isBindingSettings) return;
            try
            {
                var settings = BuildSettingsFromUi();
                PersistSettings(settings);
            }
            catch { /* Silent fail for auto-save */ }
        };

        chkKeepExistingAlbum.CheckedChanged += (s, e) =>
        {
            if (_isBindingSettings) return;
            try
            {
                var settings = BuildSettingsFromUi();
                PersistSettings(settings);
            }
            catch { /* Silent fail for auto-save */ }
        };

        chkAlbumArtistVariousArtists.CheckedChanged += (s, e) =>
        {
            if (_isBindingSettings) return;
            try
            {
                var settings = BuildSettingsFromUi();
                PersistSettings(settings);
            }
            catch { /* Silent fail for auto-save */ }
        };

        // Wire up button click events
        btnScanStart.Click += BtnScanStart_Click;
        btnScanReportOnly.Click += BtnScanReportOnly_Click;

        // Set the application icon from resources
        try
        {
            Icon = Properties.Resources.Icon;
        }
        catch { /* Icon loading failed, continue without it */ }

        InitializeNavButtons();
        _isBindingSettings = true;
        BindSettingsToUi();
        _isBindingSettings = false;
        UpdateScanFolderDisplay();

        // Ensure initial view
        ShowView("Scan");
    }

    private void Form1_Load(object? sender, EventArgs e)
    {
        // Build Spotify UI now that the handle exists
        BuildSpotifyUI();
        // Rounded corners for general buttons (central helper)
        ApplyRoundedCornersToButtons();
    }

    // Keep the struct and P/Invoke declarations here as in original file to avoid ENC errors during hot reload
    [StructLayout(LayoutKind.Sequential)]
    private struct FLASHWINFO
    {
        public uint cbSize;
        public IntPtr hwnd;
        public uint dwFlags;
        public uint uCount;
        public uint dwTimeout;
    }
    private const uint FLASHW_ALL = 3;
    private const uint FLASHW_TIMERNOFG = 12;
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool FlashWindowEx(ref FLASHWINFO pwfi);

    private void txtLog_TextChanged(object sender, EventArgs e)
    {

    }
}