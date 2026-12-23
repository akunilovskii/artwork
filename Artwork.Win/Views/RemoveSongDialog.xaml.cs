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
    private bool _checking = true;

    private RemoveSongDialog(MainWindowViewModel shell, string artist, string title, FileInfo file)
    {
        InitializeComponent();
        _shell = shell;
        _artist = artist;
        _title = title;
        _file = file;
        _playlistId = shell.YouTube.PlaylistId;
        TrackName.Text = $"{artist} · {title}";
        Filename.Text = file.Name;
        Filename.ToolTip = file.FullName;
        PlaylistName.Text = shell.YouTube.PlaylistName;
        Loaded += async (_, _) => await FindMatchAsync();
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

    internal static async Task<object> PreviewChoiceAsync(MainWindowViewModel shell, SongItem song)
    {
        var dialog = new RemoveSongDialog(shell, song.Artist, song.Title, new FileInfo(song.LocalPath!));
        try
        {
            await dialog.FindMatchAsync();
            return new { local = dialog.Local.IsChecked, remote = dialog.Remote.IsChecked, confirm = dialog.Confirm.IsEnabled };
        }
        finally { dialog.Close(); }
    }

    private async Task FindMatchAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_playlistId))
            {
                Match.Text = "Плейлист не выбран.";
                return;
            }
            Match.Text = "Проверяем плейлист…";
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(12));
            var tracks = await _shell.YouTube.ReadPlaylistAsync(timeout.Token);
            var matches = tracks.Where(t => t.Matches(_artist, _title)).Take(2).ToList();
            if (matches.Count != 1)
            {
                Match.Text = matches.Count == 0 ? "Точного совпадения нет." : "Несколько совпадений. Удаление из плейлиста отключено.";
                return;
            }
            _entry = matches[0];
            Match.Text = $"{_entry.Channel} · {_entry.Title}";
            Remote.IsChecked = Remote.IsEnabled = true;
        }
        catch (Exception) { Match.Text = "Не удалось проверить плейлист."; }
        finally
        {
            _checking = false;
            UpdateChoice();
        }
    }

    private void UpdateChoice(object sender, RoutedEventArgs e) => UpdateChoice();

    private void UpdateChoice()
    {
        bool local = Local.IsChecked == true;
        bool remote = Remote.IsChecked == true;
        Confirm.IsEnabled = !_checking && (local || remote);
        if (_checking) return;
        Hint.Text = local && remote ? "Файл попадёт в корзину, трек исчезнет из плейлиста."
            : local ? "Удалится только локальный файл. Плейлист сохранится."
            : remote ? "Файл останется в медиатеке." : "Выбери, откуда удалить трек.";
    }

    private async void Apply(object sender, RoutedEventArgs e)
    {
        if (_busy || _checking || !Confirm.IsEnabled) return;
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
                FileSystem.DeleteFile(current.FullName, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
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
