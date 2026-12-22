using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace Artwork.Win;

internal sealed record Appearance(bool Archive = false, bool Dark = false)
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork");
    private static readonly string FileName = Path.Combine(Folder, "Appearance.txt");

    public override string ToString() => (Archive ? "archive" : "studio") + (Dark ? "-dark" : "-light");

    internal static Appearance Load()
    {
        try
        {
            return File.ReadAllText(FileName).Trim() switch
            {
                "archive-dark" => new(true, true),
                "archive-light" => new(true),
                "studio-dark" => new(false, true),
                _ => new()
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new(); }
    }

    internal void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FileName, ToString());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Не удалось сохранить оформление. Выбор действует до закрытия окна.", "Artwork");
        }
    }

    internal void Apply()
    {
        var app = Application.Current;
#pragma warning disable WPF0001
        var mode = Dark ? ThemeMode.Dark : ThemeMode.Light;
        if (app.ThemeMode != mode) app.ThemeMode = mode;
#pragma warning restore WPF0001
        var resources = app.Resources;
        void Brush(string key, string light, string dark)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Dark ? dark : light));
            brush.Freeze();
            resources[key] = brush;
        }

        Brush("AppCanvasBrush", Archive ? "#F3F1E9" : "#EAE8E2", Archive ? "#101217" : "#141414");
        Brush("SurfaceBrush", Archive ? "#FBFAF5" : "#FAF9F5", Archive ? "#191C23" : "#222221");
        Brush("SubtleSurfaceBrush", "#F4F3EE", "#25272C");
        Brush("BorderBrush", "#D8D6CF", "#3C3E43");
        Brush("Ink", "#1B1B1D", "#F6F5F0");
        Brush("SecondaryTextBrush", "#595959", "#BCBEC5");
        Brush("Hover", "#E3E2DE", "#303238");
        Brush("PrimaryBrush", Archive ? "#224CC7" : "#222428", Archive ? "#3259D0" : "#AB5700");
        Brush("Accent", Archive ? "#204CCC" : "#CE2921", Archive ? "#89ABFF" : "#FFB757");
        Brush("Highlight", Archive ? "#E2EBFF" : "#E2E6EC", Archive ? "#223457" : "#48351F");
        void Gradient(string key, string top, string bottom)
        {
            var brush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(top),
                (Color)ColorConverter.ConvertFromString(bottom), 90);
            brush.Freeze();
            resources[key] = brush;
        }

        Gradient("Glass", Dark ? "#F23B414F" : "#FAFFFFFF", Dark ? "#EB1C202A" : "#CFE3E8F0");
        Brush("GlassRim", "#FFFFFFFF", "#577C8DA9");
        Brush("KeyFace", "#EFFFFFFF", "#21E4ECFF");
        Brush("KeyEdge", "#240F2549", "#33FFFFFF");
        Brush("KeyHover", "#FFDDE8FF", "#455678");
        Brush("KeyDown", "#C3D6FA", "#293D61");
        Gradient("ActivePage", Archive ? "#4B7AFF" : "#53607C", Archive ? "#1C46D3" : "#1D2332");
        Brush("Connected", "#166B49", "#7BD7AC");
        resources["DetailsRow"] = Archive ? 0 : 1;
        resources["DetailsMargin"] = Archive ? new Thickness(76, 0, 18, 0) : new Thickness(8, 18, 8, 0);
        resources["CoverAlignment"] = Archive ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        resources["CoverWidth"] = Archive ? 60d : 242d;
        resources["CoverMargin"] = Archive ? new Thickness() : new Thickness(0, 32, 0, 0);
        resources["VolumeMargin"] = Archive ? new Thickness(0, 0, 145, 0) : new Thickness(14, 20, 14, 24);
        resources["ToolsAlignment"] = Archive ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        resources["ToolsWidth"] = Archive ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        resources["ToolsMinimum"] = Archive ? 330d : 0d;
        resources["ActionMargin"] = Archive ? new Thickness(0) : new Thickness(6, 0, 6, 6);
        resources["PlaySize"] = Archive ? 46d : 62d;
        resources["TimelineRow"] = Archive ? 1 : 2;
        resources["TimelineMargin"] = Archive ? new Thickness(0, 4, 0, 0) : new Thickness(8, 12, 8, 0);
        resources["TransportColumn"] = Archive ? 1 : 0;
        resources["TransportRow"] = Archive ? 0 : 3;
        resources["TransportMargin"] = Archive ? new Thickness(8, 0, 8, 0) : new Thickness(0, 18, 0, 0);
        resources["VolumeColumn"] = Archive ? 2 : 0;
        resources["VolumeRow"] = Archive ? 0 : 4;
        resources["VolumeWidth"] = Archive ? 120d : 150d;
        resources["ActionsColumn"] = Archive ? 2 : 0;
        resources["ActionsRow"] = Archive ? 0 : 5;
        resources["PlayerDock"] = Archive ? Dock.Bottom : Dock.Right;
        resources["PlayerWidth"] = Archive ? double.NaN : 286d;
        resources["PlayerPadding"] = Archive ? new Thickness(20, 12, 20, 6) : new Thickness(14);
        resources["PlayerBackground"] = Archive ? resources["SurfaceBrush"] : new SolidColorBrush(Color.FromRgb(17, 18, 23));
        resources["PlayerInk"] = Archive ? resources["Ink"] : Brushes.WhiteSmoke;
        resources["PlayerMuted"] = Archive ? resources["SecondaryTextBrush"] : Brushes.Silver;
        resources["PlayerAccent"] = Archive ? resources["Accent"] : Brushes.WhiteSmoke;
        resources["PlayBrush"] = Archive ? resources["PrimaryBrush"] : Brushes.White;
        resources["PlayIcon"] = Archive ? Brushes.White : Brushes.Black;
        resources["PlayerHover"] = new SolidColorBrush(Archive && !Dark ? Color.FromArgb(30, 15, 25, 55) : Color.FromArgb(46, 255, 255, 255));
        resources["PlayerTitleSize"] = Archive ? 16d : 20d;
        resources["DetailColumn"] = Archive ? 2 : 3;
        resources["ArtistWidth"] = Archive ? new GridLength(0) : new GridLength(4, GridUnitType.Star);
        resources["ArtistMargin"] = Archive ? new Thickness(0, 19, 0, 0) : new Thickness();
        resources["TitleMargin"] = Archive ? new Thickness(0, 0, 10, 19) : new Thickness(0, 0, 10, 0);
        resources["ButtonRadius"] = new CornerRadius(Archive ? 1 : 5);
        resources["StudioVisibility"] = Archive ? Visibility.Collapsed : Visibility.Visible;
        resources["TrackColumns"] = Archive ? 2 : 1;
        resources["TrackMargin"] = Archive ? new Thickness() : new Thickness(0, 0, 0, 3);
        resources["TrackHeight"] = Archive ? 48d : 39d;
        resources["TrackBorder"] = Archive ? new Thickness(1) : new Thickness(2, 0, 0, 1);
    }
}
