using Artwork.Models;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Artwork.Core.Services;

public interface ITrackMetadataService
{
    Task<TrackInfo> ExtractTrackInfoAsync(string filePath);
    Task UpdateTrackMetadataAsync(TrackInfo trackInfo);
    Task UpdateTrackMetadataAndEmbedArtworkAsync(TrackInfo trackInfo, string? coverUrl, int artworkSize, int jpegQuality, IArtworkService artwork, SemaphoreSlim? semaphore = null);
}

public class TrackMetadataService(string defaultAlbum = "Russian Indie", string pattern = "%artist% - %title%") : ITrackMetadataService
{
    private readonly string defaultAlbum = defaultAlbum;
    private readonly Regex filenamePattern = CreateFilenamePattern(pattern);

    public async Task<TrackInfo> ExtractTrackInfoAsync(string filePath)
    {
        var swTotal = Stopwatch.StartNew();
        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] ExtractTrackInfoAsync START for {filePath}");
        TagLib.File? tfile = null;
        try
        {
            var sw = Stopwatch.StartNew();
            try
            {
                tfile = TagLib.File.Create(filePath);
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Create DONE in {sw.ElapsedMilliseconds}ms for {filePath}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Create ERROR after {sw.ElapsedMilliseconds}ms for {filePath}: {ex}");
                throw;
            }

            var artist = tfile.Tag.FirstPerformer?.Trim();
            if (string.IsNullOrEmpty(artist))
                artist = tfile.Tag.JoinedPerformers?.Trim();

            var trackInfo = new TrackInfo
            {
                FilePath = filePath,
                Artist = artist ?? string.Empty,
                Title = tfile.Tag.Title?.Trim() ?? string.Empty,
                AlbumArtist = tfile.Tag.AlbumArtists?.FirstOrDefault()?.Trim(),
                Album = tfile.Tag.Album?.Trim()
            };

            // If metadata is missing, try to extract from filename
            if (string.IsNullOrWhiteSpace(trackInfo.Artist) || string.IsNullOrWhiteSpace(trackInfo.Title))
            {
                var name = Path.GetFileNameWithoutExtension(filePath);
                var match = filenamePattern.Match(name);
                if (match.Success)
                {
                    if (string.IsNullOrWhiteSpace(trackInfo.Artist))
                        trackInfo.Artist = match.Groups["artist"].Value.Trim();
                    if (string.IsNullOrWhiteSpace(trackInfo.Title))
                        trackInfo.Title = match.Groups["title"].Value.Trim();
                }
            }

            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] ExtractTrackInfoAsync DONE for {filePath} in {swTotal.ElapsedMilliseconds}ms");
            return trackInfo;
        }
        finally
        {
            // Dispose TagLib file if created
            try { tfile?.Dispose(); } catch { }
        }
    }

    public async Task UpdateTrackMetadataAsync(TrackInfo trackInfo)
    {
        var swTotal = Stopwatch.StartNew();
        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] UpdateTrackMetadataAsync START for {trackInfo.FilePath}");

        TagLib.File? tfile = null;
        try
        {
            var sw = Stopwatch.StartNew();
            try
            {
                tfile = TagLib.File.Create(trackInfo.FilePath);
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Create DONE in {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Create ERROR after {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}: {ex}");
                throw;
            }

            // Apply tag updates (fast, in-memory)
            sw.Restart();
            try
            {
                tfile.Tag.Performers = new[] { trackInfo.Artist };
                tfile.Tag.AlbumArtists = new[] { trackInfo.AlbumArtist ?? trackInfo.Artist };
                tfile.Tag.Title = trackInfo.Title;
                tfile.Tag.Album = string.IsNullOrWhiteSpace(trackInfo.Album) ? defaultAlbum : trackInfo.Album;
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Tag update in-memory DONE in {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Tag update ERROR after {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}: {ex}");
                throw;
            }

            // Save on background thread but measure time (this is likely to block on network shares)
            sw.Restart();
            try
            {
                await Task.Run(() => tfile.Save());
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Save DONE in {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Save ERROR after {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}: {ex}");
                throw;
            }

            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] UpdateTrackMetadataAsync COMPLETED in {swTotal.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
        }
        finally
        {
            try { tfile?.Dispose(); } catch { }
        }
    }

    public async Task UpdateTrackMetadataAndEmbedArtworkAsync(TrackInfo trackInfo, string? coverUrl, int artworkSize, int jpegQuality, IArtworkService artwork, SemaphoreSlim? semaphore = null)
    {
        var swTotal = Stopwatch.StartNew();
        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] UpdateTrackMetadataAndEmbedArtworkAsync START for {trackInfo.FilePath}");

        TagLib.File? tfile = null;
        try
        {
            var sw = Stopwatch.StartNew();
            try
            {
                tfile = TagLib.File.Create(trackInfo.FilePath);
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Create DONE in {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Create ERROR after {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}: {ex}");
                throw;
            }

            // Apply tag updates (fast, in-memory)
            sw.Restart();
            try
            {
                tfile.Tag.Performers = new[] { trackInfo.Artist };
                tfile.Tag.AlbumArtists = new[] { trackInfo.AlbumArtist ?? trackInfo.Artist };
                tfile.Tag.Title = trackInfo.Title;
                tfile.Tag.Album = string.IsNullOrWhiteSpace(trackInfo.Album) ? defaultAlbum : trackInfo.Album;
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Tag update in-memory DONE in {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Tag update ERROR after {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}: {ex}");
                throw;
            }

            // Embed artwork using the same file handle if URL provided
            if (!string.IsNullOrEmpty(coverUrl))
            {
                try
                {
                    await artwork.DownloadAndEmbedArtworkWithFileAsync(coverUrl, tfile, artworkSize, jpegQuality, semaphore);
                    Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Artwork embedded for {trackInfo.FilePath}");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Artwork embedding ERROR for {trackInfo.FilePath}: {ex}");
                    // Don't throw - allow metadata to be saved even if artwork embedding fails
                    // Still need to save the file for metadata updates
                    sw.Restart();
                    try
                    {
                        if (semaphore != null)
                        {
                            await semaphore.WaitAsync();
                            try
                            {
                                await Task.Run(() => tfile.Save());
                            }
                            finally
                            {
                                semaphore.Release();
                            }
                        }
                        else
                        {
                            await Task.Run(() => tfile.Save());
                        }
                        sw.Stop();
                        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Save DONE in {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
                    }
                    catch (Exception saveEx)
                    {
                        sw.Stop();
                        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Save ERROR after {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}: {saveEx}");
                        throw;
                    }
                    throw;
                }
            }
            else
            {
                // No artwork URL - just save metadata
                sw.Restart();
                try
                {
                    await Task.Run(() => tfile.Save());
                    sw.Stop();
                    Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Save DONE in {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Save ERROR after {sw.ElapsedMilliseconds}ms for {trackInfo.FilePath}: {ex}");
                    throw;
                }
            }

            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] UpdateTrackMetadataAndEmbedArtworkAsync COMPLETED in {swTotal.ElapsedMilliseconds}ms for {trackInfo.FilePath}");
        }
        finally
        {
            try { tfile?.Dispose(); } catch { }
        }
    }

    private static Regex CreateFilenamePattern(string configuredPattern)
    {
        const string defaultPattern = "%artist% - %title%";
        var effectivePattern = string.IsNullOrWhiteSpace(configuredPattern) ? defaultPattern : configuredPattern.Trim();
        if (!effectivePattern.Contains("%artist%", StringComparison.OrdinalIgnoreCase) ||
            !effectivePattern.Contains("%title%", StringComparison.OrdinalIgnoreCase))
        {
            effectivePattern = defaultPattern;
        }

        var expression = Regex.Escape(effectivePattern);
        expression = Regex.Replace(
            expression,
            Regex.Escape("%artist%"),
            "(?<artist>.+?)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        expression = Regex.Replace(
            expression,
            Regex.Escape("%title%"),
            "(?<title>.+?)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        return new Regex(
            $"^{expression}$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
