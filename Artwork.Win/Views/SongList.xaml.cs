using System.Windows;
using System.Windows.Controls;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class SongList : UserControl
{
    public SongList() => InitializeComponent();

    private async void ManageSong(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is SongItem { LocalPath: { } path } song)
            await RemoveSongDialog.ShowAsync(Window.GetWindow(this), song.Artist, song.Title, path);
    }
}
