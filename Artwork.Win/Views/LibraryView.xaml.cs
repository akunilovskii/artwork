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

    private void ArrangeCommands(object sender, SizeChangedEventArgs e)
    {
        if (FilterOptions == null || Commands == null) return;
        var available = Toolbar.ActualWidth - Commands.ActualWidth - 8;
        var inline = available >= 160;
        // The grid can constrain the panel itself, but a horizontal stack measures its buttons unconstrained.
        var buttons = FilterOptions.Children.Cast<UIElement>().Sum(button => button.DesiredSize.Width);
        var filterWidth = Math.Ceiling(buttons) + Filters.Padding.Left + Filters.Padding.Right + 12;
        var wide = available >= filterWidth + 112;
        GroupDivider.Visibility = wide ? Visibility.Visible : Visibility.Hidden;
        var searchSpace = inline ? available : Toolbar.ActualWidth;
        TrackSearch.Width = wide ? Math.Min(240, available - filterWidth) : Math.Clamp(searchSpace, 0, 240);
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
