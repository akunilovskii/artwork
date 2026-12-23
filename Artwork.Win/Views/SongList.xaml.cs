using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class SongList : UserControl
{
    public SongList() => InitializeComponent();

    private void RevealSong(object sender, SelectionChangedEventArgs e)
    {
        if (Songs.SelectedItem is SongItem { LocalPath: not null } song) Songs.ScrollIntoView(song);
    }

    private void PlayFromKeyboard(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Songs.SelectedItem is SongItem { LocalPath: not null } song)
        {
            e.Handled = true;
            PlayLocal(song);
        }
    }

    private void PlayFromRow(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBoxItem { DataContext: SongItem { LocalPath: not null } song } &&
            e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(Songs, source) == sender)
            PlayLocal(song);
    }

    private void PlayLocal(SongItem song)
    {
        if (Window.GetWindow(this)?.DataContext is MainWindowViewModel shell)
            shell.Motherland.PlayLocal?.Invoke(song);
    }

    private async void ManageSong(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is SongItem { LocalPath: { } path } song)
            await RemoveSongDialog.ShowAsync(Window.GetWindow(this), song.Artist, song.Title, path);
    }
}
