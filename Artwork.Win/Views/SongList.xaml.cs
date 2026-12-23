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
        if (e.Key != Key.Enter || e.OriginalSource is Button or CheckBox || Songs.SelectedItem is not SongItem song) return;
        e.Handled = true;
        Listen(song, song.LocalPath == null || Keyboard.Modifiers.HasFlag(ModifierKeys.Control));
    }

    private void PlayPrimary(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SongItem song }) Listen(song, song.LocalPath == null);
    }

    private void PlayRemote(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SongItem song }) Listen(song, true);
    }

    private void OpenYouTube(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SongItem { CanPreview: true } song } &&
            Window.GetWindow(this)?.DataContext is MainWindowViewModel shell)
        {
            if (YouTubePreview.OpenExternal(song.VideoId!))
                MotherlandView.FindChild<YouTubePreview>(Window.GetWindow(this))?.Close();
            else shell.Motherland.Status = "Не удалось открыть браузер";
        }
    }

    private void Listen(SongItem song, bool remote)
    {
        if (Window.GetWindow(this)?.DataContext is not MainWindowViewModel shell) return;
        if (remote)
        {
            if (song.CanPreview) shell.Motherland.PreviewYouTube?.Invoke(song);
        }
        else shell.Motherland.PlayLocal?.Invoke(song);
    }

    private async void ManageSong(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is SongItem { LocalPath: { } path } song)
            await RemoveSongDialog.ShowAsync(Window.GetWindow(this), song.Artist, song.Title, path);
    }
}
