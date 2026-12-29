using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace Artwork.Win;

internal sealed record Appearance(bool Archive = false, bool Dark = false)
{
    public override string ToString() => (Archive ? "archive" : "studio") + (Dark ? "-dark" : "-light");

    internal static Appearance Parse(string? name) => name switch
    {
        "archive-dark" => new(true, true),
        "archive-light" => new(true),
        "studio-dark" => new(false, true),
        _ => new()
    };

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

        Brush("AppCanvasBrush", "#F2F4F8", "#101216");
        Brush("SurfaceBrush", "#FFFFFF", "#1B1E25");
        Brush("LibraryControlEdge", "#B8C5D6", "#515C6F");
        Brush("LibraryDisabled", "#E1E7EE", "#2C323D");
        Brush("LibraryFilters", "#DCE4EF", "#141820");
        Brush("LibraryBar", "#E9EFF6", "#202630");
        Brush("SubtleSurfaceBrush", "#F9FAFC", "#20242D");
        Brush("BorderBrush", "#D7DDE7", "#363C48");
        Brush("WindowEdge", "#8E9BB0", "#68758C");
        resources["WindowStroke"] = new Thickness(1, Dark ? 1 : 0, 1, 1);
        Brush("Ink", "#171D2B", "#F1F4FB");
        Brush("SecondaryTextBrush", "#555F73", "#B6BFD1");
        Brush("Hover", "#E7EDFA", "#2B3343");
        Brush("PrimaryBrush", "#3255D9", "#385BD8");
        Brush("YouTubePlay", "#DC2018", "#FF5148");
        Brush("Accent", "#274EC6", "#95ACFF");
        Brush("Highlight", "#DFE8FF", "#253761");
        Brush("Warning", "#935500", "#FFC367");
        Brush("ErrorInk", "#B53030", "#FF8885");
        Brush("MatchFound", "#0B706F", "#72DDD5");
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
        resources["VideoColumn"] = Archive ? 1 : 0;
        resources["VideoRow"] = Archive ? 0 : 1;
        resources["VideoHeight"] = Archive ? double.NaN : 139.5d;
        resources["VideoWidth"] = Archive ? 192d : 248d;
        resources["VideoInset"] = Archive ? new Thickness() : new Thickness(0, 0, 0, 10);
        resources["VideoSideClose"] = Archive ? Visibility.Visible : Visibility.Collapsed;
        resources["PlayerWidth"] = Archive ? double.NaN : 286d;
        resources["PlayerInset"] = Archive ? new Thickness() : new Thickness(0, 16, 16, 16);
        resources["PlayerRadius"] = Archive ? new CornerRadius(0) : (CornerRadius)app.FindResource("ControlCornerRadius");
        resources["PlayerStroke"] = new Thickness(Archive ? 0 : 1);
        resources["PlayerPadding"] = Archive ? new Thickness(20, 12, 20, 6) : new Thickness(14);
        resources["PlayerBackground"] = Archive ? resources["SurfaceBrush"] : new SolidColorBrush(Color.FromRgb(17, 18, 23));
        resources["PlayerInk"] = Archive ? resources["Ink"] : Brushes.WhiteSmoke;
        resources["PlayerMuted"] = Archive ? resources["SecondaryTextBrush"] : Brushes.Silver;
        resources["PlayerAccent"] = Archive ? resources["Accent"] : Brushes.WhiteSmoke;
        resources["PlayBrush"] = resources["PrimaryBrush"];
        resources["PlayIcon"] = Brushes.White;
        resources["PlayerHover"] = new SolidColorBrush(Archive && !Dark ? Color.FromArgb(30, 15, 25, 55) : Color.FromArgb(24, 255, 255, 255));
        resources["PlayerTitleSize"] = Archive ? 16d : 20d;
        resources["DetailColumn"] = Archive ? 2 : 3;
        resources["TrackDurationWidth"] = new GridLength(Archive ? 56 : 132);
        resources["TrackDurationAlignment"] = Archive ? TextAlignment.Right : TextAlignment.Left;
        resources["ArtistWidth"] = Archive ? new GridLength(0) : new GridLength(4, GridUnitType.Star);
        resources["ArtistMargin"] = Archive ? new Thickness(0, 19, 3, 0) : new Thickness(0, 0, 3, 0);
        resources["TitleMargin"] = Archive ? new Thickness(0, 0, 3, 19) : new Thickness(0, 0, 10, 0);
        resources["StudioVisibility"] = Archive ? Visibility.Collapsed : Visibility.Visible;
        resources["TrackColumns"] = Archive ? 2 : 1;
        resources["TrackMargin"] = Archive ? new Thickness() : new Thickness(0, 0, 0, 3);
        resources["TrackHeight"] = Archive ? 48d : 39d;
        resources["TrackBorder"] = new Thickness(0, 0, 0, 1);
    }
}
