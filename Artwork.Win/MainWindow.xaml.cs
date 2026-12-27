using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Artwork.Core.Configuration;
using Artwork.Win.Services;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Artwork.Win.ViewModels;

namespace Artwork.Win;

public partial class MainWindow : Window
{
    private readonly ISettingsStore _store;
    private bool _maximized;

    public MainWindow(MainWindowViewModel viewModel, ISettingsStore store)
    {
        _store = store;
        InitializeComponent();

        // With glass disabled, WindowChrome passes the value to CreateRoundRectRgn as a diameter.
        var radius = (CornerRadius)FindResource("ControlCornerRadius");
        WindowChrome.GetWindowChrome(this).CornerRadius = new CornerRadius(2 * radius.TopLeft);

        SizeChanged += (_, _) => Resources["WideHeader"] = ActualWidth >= 1110 ? Visibility.Visible : Visibility.Collapsed;
        DataContext = viewModel;
        _ = LoadDiscAsync();
        SetAppearance(Appearance.Parse(store.Current.Appearance), false);
        RestoreSize();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetIconicThumbnail(IntPtr window, IntPtr bitmap, uint flags);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);

    private void DisableSystemBackdrop()
    {
        // WPF reapplies the system backdrop on theme changes, outside the rounded region.
        if (PresentationSource.FromVisual(this) is not HwndSource source) return;
        const int DwmwaSystemBackdropType = 38;
        int noBackdrop = 1; // DWMSBT_NONE
        DwmSetWindowAttribute(source.Handle, DwmwaSystemBackdropType, ref noBackdrop, sizeof(int));
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var source = (HwndSource)PresentationSource.FromVisual(this);
        source.AddHook(ThumbnailMessage);
        DisableSystemBackdrop();
        int enabled = 1;
        DwmSetWindowAttribute(source.Handle, 7, ref enabled, sizeof(int)); // DWMWA_FORCE_ICONIC_REPRESENTATION
        DwmSetWindowAttribute(source.Handle, 10, ref enabled, sizeof(int)); // DWMWA_HAS_ICONIC_BITMAP
    }

    private static IntPtr ThumbnailMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int RequestThumbnail = 0x0323;
        if (message != RequestThumbnail) return IntPtr.Zero;
        int width = (int)((lParam.ToInt64() >> 16) & 0xffff);
        if (width == 0) return IntPtr.Zero;
        using var strip = new System.Drawing.Bitmap(Math.Min(width, 220), 2);
        var bitmap = strip.GetHbitmap(System.Drawing.Color.FromArgb(30, 32, 40));
        if (bitmap == IntPtr.Zero) return IntPtr.Zero;
        try { handled = DwmSetIconicThumbnail(hwnd, bitmap, 0) == 0; }
        finally { DeleteObject(bitmap); }
        return IntPtr.Zero;
    }

    private void OpenService(object sender, RoutedEventArgs e)
    {
        var section = ((FrameworkElement)sender).Name;
        ((MainWindowViewModel)DataContext).ShowSettingsCommand.Execute(null);
        Dispatcher.InvokeAsync(() => Views.MotherlandView.FindChild<Views.SettingsView>(this)?.Reveal(section),
            System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void RestoreSize()
    {
        var size = _store.Current.Window;
        if (size == null || size.Width < MinWidth || size.Height < MinHeight) return;
        Width = Math.Min(size.Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(size.Height, SystemParameters.WorkArea.Height);
        if (size.Maximized) WindowState = WindowState.Maximized;
    }

    protected override void OnStateChanged(EventArgs e)
    {
        if (WindowState != WindowState.Minimized) _maximized = WindowState == WindowState.Maximized;
        base.OnStateChanged(e);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel) return;
        ((MainWindowViewModel)DataContext).Motherland.CancelVolumeDelay();
        if (!RestoreBounds.IsEmpty)
            _store.Current.Window = new WindowSize(RestoreBounds.Width, RestoreBounds.Height, _maximized);
        Views.MotherlandView.FindChild<Views.MotherlandView>(this)?.CapturePlayback(_store.Current);
        SavePreferences();
    }

    private void SavePreferences()
    {
        try
        {
            _store.SaveState();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning("Could not save preferences: {0}", ex.Message);
        }
    }

    internal Appearance Look { get; private set; } = new();

    internal void SetAppearance(Appearance look, bool save = true)
    {
        var layoutChanged = Look.Archive != look.Archive;
        Look = look;
        look.Apply();
        DisableSystemBackdrop();
        _ = ((MainWindowViewModel)DataContext).Motherland.SetLayoutAsync(look.Archive);
        if (layoutChanged) Views.MotherlandView.FindChild<Views.MotherlandView>(this)?.RefreshPanelCover();
        SkinName.Text = look.Archive ? "Фонотека" : "Эфир";
        ArchiveItem.FontWeight = look.Archive ? FontWeights.Bold : FontWeights.Normal;
        StudioItem.FontWeight = look.Archive ? FontWeights.Normal : FontWeights.Bold;
        ThemeButton.Content = look.Dark ? "\uE706" : "\uE708";
        ThemeButton.ToolTip = look.Dark ? "Включить светлую тему" : "Включить тёмную тему";
        if (save)
        {
            _store.Current.Appearance = look.ToString();
            SavePreferences();
        }
    }

    private void ChooseStudio(object sender, RoutedEventArgs e) => SetAppearance(Look with { Archive = false });
    private void ChooseArchive(object sender, RoutedEventArgs e) => SetAppearance(Look with { Archive = true });
    private void ChangeTheme(object sender, RoutedEventArgs e) => SetAppearance(Look with { Dark = !Look.Dark });

    private void Minimize(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void ToggleWindow(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    private void Exit(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    private async Task LoadDiscAsync()
    {
        Resources["CompactDisc"] = await Task.Run(CreateDisc);
    }

    private static BitmapSource CreateDisc()
    {
        // Render once at twice the display resolution. The reflections are angular,
        // with a slight phase shift between channels to suggest diffraction.
        const int size = 720;
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            double dx = 2.0 * (x + .5) / size - 1;
            double dy = 2.0 * (y + .5) / size - 1;
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (r > 1 || r < .125) continue;
            var angle = Math.Atan2(dy, dx) + .28;
            var shine = Math.Cos(angle * 4) * 18 + Math.Cos(angle * 8 - .7) * 10;
            var light = 218 + shine + 12 * Math.Sin(2 * angle) + 1.7 * Math.Cos(r * 920);
            var spectrum = 22 * Math.Pow(Math.Abs(Math.Cos(3 * angle + .4)), 8);
            if (r > .968 || r < .31)
            {
                light = 174 + shine;
                spectrum = 0;
                if (r is < .14 or > .992 or > .265 and < .28 or > .302 and < .31) light = 247;
            }
            int offset = (y * size + x) * 4;
            for (var c = 0; c < 3; c++)
                pixels[offset + c] = (byte)Math.Clamp(light + (2 - c) * 3 + spectrum * Math.Sin(angle * 20 + c * 2.1), 0, 255);
            pixels[offset + 3] = r < .26 ? (byte)140 : (byte)255;
        }
        var image = BitmapSource.Create(size, size, 192, 192, PixelFormats.Bgra32, null, pixels, size * 4);
        image.Freeze();
        return image;
    }
}
