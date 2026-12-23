using System.ComponentModel;
using System.IO;
using System.Windows;
using Artwork.Core.Services;
using Artwork.Win.ViewModels;
using Microsoft.VisualBasic.FileIO;

namespace Artwork.Win.Views;

public partial class RemoveSongDialog : Window
{
    private readonly MainWindowViewModel _shell;
    private readonly string _artist;
    private readonly string _title;
    private readonly FileInfo _file;
    private readonly string _playlistId;
    private readonly CancellationTokenSource _lifetime = new();
    private YouTubePlaylistEntry? _entry;
    private bool _busy;

    private RemoveSongDialog(MainWindowViewModel shell, string artist, string title, FileInfo file)
    {
        InitializeComponent();
        _shell = shell;
        _artist = artist;
        _title = title;
        _file = file;
        _playlistId = shell.YouTube.PlaylistId;
        TrackName.Text = $"{artist} · {title}";
        Filename.Text = file.FullName;
        PlaylistName.Text = shell.YouTube.PlaylistName;
        Loaded += FindMatch;
    }

    private static bool IsLocal(FileInfo file, string folder) =>
        file.Exists && (file.Attributes & FileAttributes.ReparsePoint) == 0 &&
        file.Extension.ToLowerInvariant() is ".mp3" or ".m4a" &&
        string.Equals(file.DirectoryName, Path.TrimEndingDirectorySeparator(folder), StringComparison.OrdinalIgnoreCase);

    public static async Task ShowAsync(Window owner, string artist, string title, string path)
    {
        if (owner.DataContext is not MainWindowViewModel shell) return;
        var file = new FileInfo(path);
        if (!IsLocal(file, shell.Motherland.MusicFolder))
        {
            shell.ShowNotification("Файл недоступен в выбранной папке.");
            return;
        }

        var dialog = new RemoveSongDialog(shell, artist, title, file) { Owner = owner };
        if (dialog.ShowDialog() == true)
        {
            await shell.RefreshAfterRemovalAsync(dialog.Local.IsChecked == true, dialog.Remote.IsChecked == true);
            shell.ShowNotification(dialog.Hint.Text);
        }
    }

    private async void FindMatch(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_playlistId))
        {
            Match.Text = "Выбери плейлист в YouTube Music.";
            return;
        }
        Match.Text = "Проверяем плейлист…";
        try
        {
            var tracks = await _shell.YouTube.ReadPlaylistAsync(_lifetime.Token);
            var matches = tracks.Where(t => t.Matches(_artist, _title)).Take(2).ToList();
            if (matches.Count != 1)
            {
                Match.Text = matches.Count == 0 ? "Точного совпадения нет." : "Несколько совпадений. Удаление из плейлиста отключено.";
                return;
            }
            _entry = matches[0];
            Match.Text = $"{_entry.Channel} · {_entry.Title}";
            Remote.IsEnabled = !_busy;
        }
        catch (Exception) { Match.Text = "Не удалось проверить плейлист."; }
    }

    private void UpdateChoice(object sender, RoutedEventArgs e)
    {
        bool local = Local.IsChecked == true;
        bool remote = Remote.IsChecked == true;
        Confirm.IsEnabled = local || remote;
        Confirm.Content = local && remote ? "Убрать из обоих" : local ? "В корзину" : remote ? "Убрать из плейлиста" : "Убрать";
        Hint.Text = local ? "Файл можно восстановить из корзины. Отметка «Одобрено» исчезнет."
            : "Пока файл в папке музыки, трек остаётся одобренным.";
    }

    private async void Apply(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        bool local = Local.IsChecked == true;
        bool remote = Remote.IsChecked == true;
        bool removed = false;
        _busy = true;
        Confirm.IsEnabled = Cancel.IsEnabled = Local.IsEnabled = Remote.IsEnabled = false;
        Hint.Text = "Выполняем…";
        try
        {
            if (remote)
            {
                if (_entry == null || _shell.YouTube.PlaylistId != _playlistId) throw new InvalidOperationException();
                await _shell.YouTube.RemoveEntryAsync(_entry, _lifetime.Token);
                removed = true;
            }
            if (local)
            {
                var current = new FileInfo(_file.FullName);
                if (!IsLocal(current, _shell.Motherland.MusicFolder) || current.Length != _file.Length ||
                    current.LastWriteTimeUtc != _file.LastWriteTimeUtc) throw new IOException();
                if (string.Equals(_shell.Motherland.LocalSong?.LocalPath, current.FullName, StringComparison.OrdinalIgnoreCase))
                    _shell.Motherland.LocalTransport?.Invoke("stop");
                FileSystem.DeleteFile(current.FullName, UIOption.AllDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
            }
            Hint.Text = local && remote ? "Файл в корзине. Трек убран из плейлиста."
                : local ? "Файл перемещён в корзину." : "Трек убран из плейлиста.";
        }
        catch (Exception)
        {
            if (!removed)
            {
                _busy = false;
                Confirm.IsEnabled = Cancel.IsEnabled = Local.IsEnabled = true;
                Remote.IsEnabled = _entry != null;
                Hint.Text = remote ? "Не удалось подтвердить удаление из плейлиста. Файл оставлен на месте."
                    : "Файл не перемещён. Проверь папку или отмени действие.";
                return;
            }
            Local.IsChecked = false;
            Hint.Text = "Трек убран из плейлиста. Файл остался на диске.";
        }
        _busy = false;
        DialogResult = true;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_busy) e.Cancel = true;
        else _lifetime.Cancel();
        base.OnClosing(e);
    }
}
