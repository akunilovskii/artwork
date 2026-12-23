using System.Windows;
using System.Windows.Controls;

namespace Artwork.Win.Views;

public partial class LibraryView : UserControl
{
    public LibraryView() => InitializeComponent();

    private void ArrangeCommands(object sender, SizeChangedEventArgs e)
    {
        var inline = Toolbar.ActualWidth >= 845;
        Grid.SetRow(Commands, inline ? 0 : 1);
        Grid.SetColumn(Commands, inline ? 3 : 0);
        Grid.SetColumnSpan(Commands, inline ? 1 : 4);
        Commands.Margin = inline ? new Thickness(8, 0, 0, 0) : new Thickness(0, 8, 0, 0);
    }
}
