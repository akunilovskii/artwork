using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Artwork.Win.ViewModels;

public sealed record SongItem(int Number, string Title, string Artist, string Detail, object? Cover, string? LocalPath = null)
{
    public static SongItem FromVideo(int number, string id, string title, string channel)
    {
        var artist = channel.EndsWith(" - Topic", StringComparison.Ordinal) ? channel[..^8] : channel;
        var image = Regex.IsMatch(id, @"^[a-zA-Z0-9_-]{11}$") ? $"https://i.ytimg.com/vi/{id}/default.jpg" : null;
        return new SongItem(number, title, artist, "", image);
    }
}

internal sealed class FolderSongs
{
    private readonly object _gate = new();
    private Dictionary<string, (long Size, DateTime Changed, SongItem Song)> _cache = [];
    private SongItem[] _items = [];

    public SongItem[] ReadFolder(string folder, CancellationToken token)
    {
        lock (_gate) return ReadChanges(folder, token);
    }

    private SongItem[] ReadChanges(string folder, CancellationToken token)
    {
        var files = Directory.EnumerateFiles(folder, "*", SearchOption.TopDirectoryOnly)
            .Where(path => Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".m4a")
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
        var songs = new List<SongItem>();
        var updated = new Dictionary<string, (long, DateTime, SongItem)>();
        foreach (var path in files)
        {
            token.ThrowIfCancellationRequested();
            var fileInfo = new FileInfo(path);
            if (!fileInfo.Exists) continue;
            int number = songs.Count + 1;
            if (_cache.TryGetValue(path, out var saved) && fileInfo.Length == saved.Size &&
                fileInfo.LastWriteTimeUtc == saved.Changed)
            {
                var item = saved.Song.Number == number ? saved.Song : saved.Song with { Number = number };
                songs.Add(item);
                updated[path] = (saved.Size, saved.Changed, item);
                continue;
            }

            var stem = Regex.Replace(Path.GetFileNameWithoutExtension(path), @"^\d+\s*[-.]\s+", "");
            var parts = stem.Split(" - ", 2);
            var title = parts[^1];
            var artist = parts.Length == 2 ? parts[0] : "Неизвестный исполнитель";
            var detail = Path.GetExtension(path)[1..].ToUpperInvariant();
            BitmapImage? cover = null;
            try
            {
                using var file = TagLib.File.Create(path);
                if (!string.IsNullOrWhiteSpace(file.Tag.Title)) title = file.Tag.Title;
                if (!string.IsNullOrWhiteSpace(file.Tag.JoinedPerformers)) artist = file.Tag.JoinedPerformers;
                var time = file.Properties.Duration;
                if (time.TotalSeconds > 0) detail = $"{(int)time.TotalMinutes}:{time.Seconds:00}";
                if (file.Tag.Pictures.FirstOrDefault() is { } picture)
                {
                    using var stream = new MemoryStream(picture.Data.Data);
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth = 88;
                    image.StreamSource = stream;
                    image.EndInit();
                    image.Freeze();
                    cover = image;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TagLib.CorruptFileException
                or TagLib.UnsupportedFormatException or NotSupportedException or FormatException or ArgumentException)
            {
                // Keep the filename fallback when tags or embedded artwork are unreadable.
            }
            var song = new SongItem(number, title, artist, detail, cover, path);
            songs.Add(song);
            updated[path] = (fileInfo.Length, fileInfo.LastWriteTimeUtc, song);
        }
        _cache = updated;
        if (!_items.SequenceEqual(songs)) _items = songs.ToArray();
        return _items;
    }
}

public sealed partial class SongCollection(string emptyHint) : ObservableObject
{
    private readonly string _emptyHint = emptyHint;
    [ObservableProperty] private SongItem[] items = [];
    [ObservableProperty] private string message = emptyHint;
    [ObservableProperty] private string query = "";
    [ObservableProperty] private bool toolsOpen;

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ToggleTools() => ToolsOpen = !ToolsOpen;

    public IEnumerable<SongItem> Visible => string.IsNullOrWhiteSpace(Query) ? Items :
        Items.Where(item => item.Title.Contains(Query.Trim(), StringComparison.CurrentCultureIgnoreCase)
            || item.Artist.Contains(Query.Trim(), StringComparison.CurrentCultureIgnoreCase));

    public string EmptyText => Items.Length == 0 ? Message : "Ничего не найдено";
    private CancellationTokenSource? _loading;

    partial void OnQueryChanged(string value) => OnPropertyChanged(nameof(Visible));
    partial void OnMessageChanged(string value) => OnPropertyChanged(nameof(EmptyText));
    partial void OnItemsChanged(SongItem[] value)
    {
        OnPropertyChanged(nameof(Visible));
        OnPropertyChanged(nameof(EmptyText));
    }

    public async Task LoadAsync(Func<CancellationToken, Task<SongItem[]>>? load, bool keepRows = false)
    {
        _loading?.Cancel();
        using var request = new CancellationTokenSource();
        _loading = request;
        if (!keepRows || load == null) Items = [];
        Message = load == null ? _emptyHint : "Загружаем треки…";
        try
        {
            if (load == null) return;
            var songs = await load(request.Token);
            if (request.IsCancellationRequested) return;
            Items = songs;
            Message = songs.Length == 0 ? "Здесь пока нет треков" : "";
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception)
        {
            if (request.IsCancellationRequested) return;
            Items = [];
            Message = "Не удалось загрузить треки. Попробуй обновить список.";
        }
        finally { if (_loading == request) _loading = null; }
    }
}
