using System.Windows;
using System.Windows.Controls;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class YouTubeView : UserControl
{
    public YouTubeView() => InitializeComponent();

    private async void ToolsVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && DataContext is YouTubeViewModel model) await model.CheckFolderAsync();
    }
}
