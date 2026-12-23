using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Artwork.Win.ViewModels;

namespace Artwork.Win;

public partial class MainWindow : Window
{
    private sealed record WindowSize(double Width, double Height, bool Maximized);
    private static readonly string SizePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork", "WindowSize.json");
    private bool _maximized;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        SizeChanged += (_, _) => Resources["WideHeader"] = ActualWidth >= 1110 ? Visibility.Visible : Visibility.Collapsed;
        DataContext = viewModel;
        Resources["CompactDisc"] = CreateDisc();
        SetAppearance(Appearance.Load(), false);
        RestoreSize();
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
        try
        {
            if (!File.Exists(SizePath)) return;
            var size = JsonSerializer.Deserialize<WindowSize>(File.ReadAllText(SizePath));
            if (size == null || size.Width < MinWidth || size.Height < MinHeight) return;
            Width = Math.Min(size.Width, SystemParameters.WorkArea.Width);
            Height = Math.Min(size.Height, SystemParameters.WorkArea.Height);
            if (size.Maximized) WindowState = WindowState.Maximized;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            System.Diagnostics.Trace.TraceWarning("Could not restore window size: {0}", ex.Message);
        }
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
        ((MainWindowViewModel)DataContext).Motherland.FlushVolume();
        if (RestoreBounds.IsEmpty) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SizePath)!);
            var size = new WindowSize(RestoreBounds.Width, RestoreBounds.Height, _maximized);
            File.WriteAllText(SizePath, JsonSerializer.Serialize(size));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning("Could not save window size: {0}", ex.Message);
        }
    }

    internal Appearance Look { get; private set; } = new();

    internal void SetAppearance(Appearance look, bool save = true)
    {
        Look = look;
        look.Apply();
        _ = ((MainWindowViewModel)DataContext).Motherland.SetLayoutAsync(look.Archive);
        SkinName.Text = look.Archive ? "Фонотека" : "Эфир";
        ArchiveItem.FontWeight = look.Archive ? FontWeights.Bold : FontWeights.Normal;
        StudioItem.FontWeight = look.Archive ? FontWeights.Normal : FontWeights.Bold;
        ThemeButton.Content = look.Dark ? "\uE706" : "\uE708";
        ThemeButton.ToolTip = look.Dark ? "Включить светлую тему" : "Включить тёмную тему";
        if (save) look.Save();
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
