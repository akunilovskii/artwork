using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Artwork.Win.ViewModels;

namespace Artwork.Win;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        var icon = BitmapDecoder.Create(new Uri("pack://application:,,,/app.ico"),
            BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        Mark.Source = icon.Frames.MaxBy(frame => frame.PixelWidth);
        Resources["CompactDisc"] = CreateDisc();
        SetAppearance(Appearance.Load(), false);
    }

    internal Appearance Look { get; private set; } = new();

    internal void SetAppearance(Appearance look, bool save = true)
    {
        Look = look;
        look.Apply();
        SkinButton.Content = look.Archive ? "04   Архив" : "01   Студия";
        ThemeButton.Content = look.Dark ? "\uE706" : "\uE708";
        ThemeButton.ToolTip = look.Dark ? "Включить светлую тему" : "Включить тёмную тему";
        if (save) look.Save();
    }

    private void ChangeSkin(object sender, RoutedEventArgs e) => SetAppearance(Look with { Archive = !Look.Archive });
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
