using System.Windows;
using System.Windows.Controls;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class LibraryView : UserControl
{
    public LibraryView() => InitializeComponent();

    private void ListenVersion(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SongItem song } && Window.GetWindow(this)?.DataContext is MainWindowViewModel shell)
            shell.Motherland.PreviewYouTube?.Invoke(song);
    }

    private void ArrangeHeader(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged) return;
        var stacked = e.NewSize.Width < 900;
        foreach (var title in new[] { LibraryTitle, YouTubeTitle })
        {
            DockPanel.SetDock(title, stacked ? Dock.Top : Dock.Left);
            title.Margin = stacked ? new Thickness(0, 0, 0, 5) : new Thickness(0, 0, 14, 0);
        }
    }

    private void ArrangeCommands(object sender, SizeChangedEventArgs e)
    {
        var available = Toolbar.ActualWidth - Commands.ActualWidth - 8;
        var inline = available >= 194;
        var wide = available >= 770;
        var searchSpace = inline ? available : Toolbar.ActualWidth;
        TrackSearch.Width = wide ? Math.Min(300, available - 560) : Math.Clamp(searchSpace, 0, 300);
        Grid.SetColumnSpan(TrackSearch, inline ? 1 : 3);
        Grid.SetRow(Filters, wide ? 0 : 2);
        Grid.SetColumn(Filters, wide ? 1 : 0);
        Grid.SetColumnSpan(Filters, wide ? 1 : 3);
        Filters.Margin = wide ? new Thickness(12, 0, 0, 0) : new Thickness(0, 6, 0, 0);
        Grid.SetRow(Commands, inline ? 0 : 1);
        Grid.SetColumn(Commands, inline ? 2 : 0);
        Grid.SetColumnSpan(Commands, inline ? 1 : 3);
        Commands.Margin = inline ? new Thickness(8, 0, 0, 0) : new Thickness(0, 8, 0, 0);
    }
}
