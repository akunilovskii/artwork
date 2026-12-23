using System.Windows;
using System.Windows.Controls;

namespace Artwork.Win.Views;

public partial class LibraryView : UserControl
{
    public LibraryView() => InitializeComponent();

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
        Grid.SetColumnSpan(TrackSearch, inline ? 1 : 2);
        ActionDivider.Visibility = inline ? Visibility.Visible : Visibility.Hidden;
        Grid.SetRow(Commands, inline ? 0 : 1);
        Grid.SetColumn(Commands, inline ? 1 : 0);
        Grid.SetColumnSpan(Commands, inline ? 1 : 2);
        Commands.Margin = inline ? new Thickness(8, 0, 0, 0) : new Thickness(0, 8, 0, 0);
    }
}
