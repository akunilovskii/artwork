using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;
using Artwork.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Artwork.Win.ViewModels;

public sealed record SongItem(int Number, string Title, string Artist, string Detail, object? Cover, string? LocalPath = null,
    string? PlaylistStatus = null, bool? InPlaylist = null, string? RemoteTitle = null,
    string? RemoteArtist = null, string? VideoId = null, bool Review = false, YouTubeCandidateItem? Candidate = null, double Seconds = 0, double RemoteSeconds = 0)
{
    public string Duration => FormatDuration(Seconds);
    public string RemoteDuration => FormatDuration(RemoteSeconds);

    internal static string FormatDuration(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0) return "";
        var total = (int)seconds;
        return total >= 3600 ? $"{total / 3600}:{total / 60 % 60:00}:{total % 60:00}" : $"{total / 60}:{total % 60:00}";
    }

    public bool CanPreview => VideoId is { Length: 11 } && VideoId.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');

    public bool ReadyToAdd => !Review && InPlaylist == false && CanPreview && Candidate?.CanSelect == true;
    public string? RemoteCover => CanPreview ? Thumbnail(VideoId!) : null;
    private static string Thumbnail(string id) => $"https://i.ytimg.com/vi/{id}/mqdefault.jpg";

    public static SongItem FromVideo(int number, string id, string title, string channel)
    {
        var artist = channel.EndsWith(" - Topic", StringComparison.Ordinal) ? channel[..^8] : channel;
        var image = Regex.IsMatch(id, @"^[a-zA-Z0-9_-]{11}$") ? Thumbnail(id) : null;
        return new SongItem(number, title, artist, "", image, VideoId: id);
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
            double seconds = 0;
            BitmapImage? cover = null;
            try
            {
                using var file = TagLib.File.Create(path);
                if (!string.IsNullOrWhiteSpace(file.Tag.Title)) title = file.Tag.Title;
                if (!string.IsNullOrWhiteSpace(file.Tag.JoinedPerformers)) artist = file.Tag.JoinedPerformers;
                var time = file.Properties.Duration;
                seconds = time.TotalSeconds;
                if (time.TotalSeconds > 0) detail = SongItem.FormatDuration(seconds);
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
            var song = new SongItem(number, title, artist, detail, cover, path, Seconds: seconds);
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
    [ObservableProperty] private SongItem? current;
    [ObservableProperty] private SongItem[] items = [];
    [ObservableProperty] private string message = emptyHint;
    [ObservableProperty] private string query = "";
    [ObservableProperty] private bool loadedEmpty;
    [ObservableProperty] private bool isLoaded;
    [ObservableProperty] private bool isLoading;

    public string CountLabel
    {
        get
        {
            int count = Items.Length;
            string unit = count % 100 is >= 11 and <= 14 ? "треков" : (count % 10) switch
            {
                1 => "трек",
                2 or 3 or 4 => "трека",
                _ => "треков"
            };
            return $"{count} {unit}";
        }
    }

    public IEnumerable<SongItem> Visible
    {
        get
        {
            var query = Query.Trim();
            if (query.Length == 0) return Items;
            const StringComparison comparison = StringComparison.CurrentCultureIgnoreCase;
            return Items.Where(item => item.Title.Contains(query, comparison) || item.Artist.Contains(query, comparison)
                || item.RemoteTitle?.Contains(query, comparison) == true || item.RemoteArtist?.Contains(query, comparison) == true);
        }
    }

    public string EmptyText => Items.Length == 0 ? Message : "Ничего не найдено";
    private CancellationTokenSource? _loading;

    partial void OnQueryChanged(string value) => OnPropertyChanged(nameof(Visible));
    partial void OnMessageChanged(string value) => OnPropertyChanged(nameof(EmptyText));
    partial void OnItemsChanged(SongItem[] value)
    {
        OnPropertyChanged(nameof(Visible));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(CountLabel));
    }

    public async Task LoadAsync(Func<CancellationToken, Task<SongItem[]>>? load, bool keepRows = false)
    {
        _loading?.Cancel();
        using var request = new CancellationTokenSource();
        _loading = request;
        IsLoading = load != null;
        IsLoaded = false;
        LoadedEmpty = false;
        if (!keepRows || load == null) Items = [];
        Message = load == null ? _emptyHint : "Загружаем треки…";
        try
        {
            if (load == null) return;
            var songs = await load(request.Token);
            if (request.IsCancellationRequested) return;
            Items = songs;
            LoadedEmpty = songs.Length == 0;
            IsLoaded = true;
            Message = songs.Length == 0 ? "Здесь пока нет треков" : "";
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception)
        {
            if (request.IsCancellationRequested) return;
            Items = [];
            Message = "Не удалось загрузить треки. Попробуй обновить список.";
        }
        finally
        {
            if (_loading == request)
            {
                _loading = null;
                IsLoading = false;
            }
        }
    }
}
