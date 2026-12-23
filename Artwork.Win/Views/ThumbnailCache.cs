using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private static readonly string ThumbnailPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork", "MotherlandCovers.json");
    private readonly Dictionary<string, BitmapSource> _recentCovers = [];
    private readonly SemaphoreSlim _cacheWriter = new(1, 1);

    private async Task RestoreThumbnailsAsync()
    {
        try
        {
            var saved = await Task.Run(() =>
            {
                var result = new Dictionary<string, BitmapSource>();
                if (!File.Exists(ThumbnailPath) || new FileInfo(ThumbnailPath).Length > 4_000_000) return result;
                using var input = File.OpenRead(ThumbnailPath);
                var images = JsonSerializer.Deserialize<Dictionary<string, byte[]>>(input);
                if (images == null) return result;
                foreach (var (key, data) in images.Take(48))
                {
                    using var stream = new MemoryStream(data);
                    var frame = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    frame.Freeze();
                    result[key] = frame;
                }
                return result;
            });
            if (!IsLoaded) return;
            foreach (var (key, image) in saved) _recentCovers.TryAdd(key, image);
            ApplyThumbnails(Model.VisibleRows);
            if (Model.LocalSong == null && _coverWidth == 0 && Model.Selected?.Thumbnail is { } fallback)
                CoverImage.Source = fallback;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or
            NotSupportedException or ArgumentException or FormatException) { }
    }

    private void ApplyThumbnails(IEnumerable<PlayerRow> rows)
    {
        foreach (var row in rows)
            if (row.Thumbnail == null && _recentCovers.TryGetValue(row.Key, out var image)) row.Thumbnail = image;
    }

    private async Task SaveThumbnailsAsync(PlayerRow[] rows)
    {
        if (Environment.GetCommandLineArgs().Contains("--preview")) return;
        await _cacheWriter.WaitAsync();
        try
        {
            var images = rows.Where(row => row.Thumbnail != null).Select(row => (row.Key, Image: row.Thumbnail!))
                .Concat(_recentCovers.Select(pair => (Key: pair.Key, Image: pair.Value))).DistinctBy(item => item.Key).Take(48).ToArray();
            if (images.Length == 0) return;
            await Task.Run(() =>
            {
                var saved = new Dictionary<string, byte[]>();
                foreach (var (key, image) in images)
                {
                    using var output = new MemoryStream();
                    var encoder = new JpegBitmapEncoder { QualityLevel = 85 };
                    encoder.Frames.Add(BitmapFrame.Create(image));
                    encoder.Save(output);
                    saved[key] = output.ToArray();
                }
                Directory.CreateDirectory(Path.GetDirectoryName(ThumbnailPath)!);
                File.WriteAllBytes(ThumbnailPath + ".tmp", JsonSerializer.SerializeToUtf8Bytes(saved));
                File.Move(ThumbnailPath + ".tmp", ThumbnailPath, true);
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or
            NotSupportedException or ArgumentException or System.Runtime.InteropServices.COMException) { }
        finally { _cacheWriter.Release(); }
    }
}
