using System.Windows;
using System.Windows.Controls;

namespace Artwork.Win.Views;

public partial class LibraryView : UserControl
{
    public LibraryView() => InitializeComponent();

    private void ArrangeHeader(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged) return;
        Picker.Width = Math.Clamp(e.NewSize.Width * .39, 294, 410);
        ArrangeCommands(sender, e);
    }

    private void ArrangeCommands(object sender, SizeChangedEventArgs e)
    {
        var inline = ActualWidth - 32 >= Commands.ActualWidth + 210;
        Grid.SetRow(Commands, inline ? 0 : 1);
        Grid.SetColumn(Commands, inline ? 1 : 0);
        Grid.SetColumnSpan(Commands, inline ? 1 : 2);
        Commands.Margin = inline ? new Thickness(8, 0, 0, 0) : new Thickness(0, 8, 0, 0);
    }
}
