using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using TagLib;

namespace Artwork.Core.Services;

public interface IArtworkService
{
    Task DownloadAndEmbedArtworkAsync(string coverUrl, string filePath, int size = 500, int quality = 70, SemaphoreSlim? semaphore = null);
    Task DownloadAndEmbedArtworkWithFileAsync(string coverUrl, TagLib.File file, int size = 500, int quality = 70, SemaphoreSlim? semaphore = null);
}

public class ArtworkService(HttpClient httpClient) : IArtworkService
{
    private readonly HttpClient httpClient = httpClient;

    public async Task DownloadAndEmbedArtworkAsync(string coverUrl, string filePath, int size = 500, int quality = 70, SemaphoreSlim? semaphore = null)
    {
        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndEmbedArtworkAsync START for {filePath} from {coverUrl}");
        var swTotal = Stopwatch.StartNew();
        try
        {
            var imageBytes = await DownloadAndProcessImageAsync(coverUrl, size, quality);
            if (imageBytes == null)
            {
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndEmbedArtworkAsync: image download/processing returned null for {filePath}");
                return;
            }

            await EmbedArtworkAsync(filePath, imageBytes, semaphore);

            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndEmbedArtworkAsync DONE for {filePath} in {swTotal.ElapsedMilliseconds}ms");
        }
        catch (Exception ex)
        {
            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndEmbedArtworkAsync ERROR for {filePath} after {swTotal.ElapsedMilliseconds}ms: {ex}");
            throw;
        }
    }

    public async Task DownloadAndEmbedArtworkWithFileAsync(string coverUrl, TagLib.File file, int size = 500, int quality = 70, SemaphoreSlim? semaphore = null)
    {
        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndEmbedArtworkWithFileAsync START for {file.Name} from {coverUrl}");
        var swTotal = Stopwatch.StartNew();
        try
        {
            var imageBytes = await DownloadAndProcessImageAsync(coverUrl, size, quality);
            if (imageBytes == null)
            {
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndEmbedArtworkWithFileAsync: image download/processing returned null for {file.Name}");
                return;
            }

            await EmbedArtworkToFileAsync(file, imageBytes, semaphore);

            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndEmbedArtworkWithFileAsync DONE for {file.Name} in {swTotal.ElapsedMilliseconds}ms");
        }
        catch (Exception ex)
        {
            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndEmbedArtworkWithFileAsync ERROR for {file.Name} after {swTotal.ElapsedMilliseconds}ms: {ex}");
            throw;
        }
    }

    [SupportedOSPlatform("windows6.1")]
    private async Task<byte[]?> DownloadAndProcessImageAsync(string coverUrl, int size, int quality)
    {
        var swTotal = Stopwatch.StartNew();
        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndProcessImageAsync START {coverUrl}");

        try
        {
            // HTTP GET
            var sw = Stopwatch.StartNew();
            HttpResponseMessage response;
            try
            {
                response = await httpClient.GetAsync(coverUrl);
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] GetAsync DONE in {sw.ElapsedMilliseconds}ms Status={response.StatusCode}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] GetAsync ERROR after {sw.ElapsedMilliseconds}ms: {ex}");
                throw;
            }

            if (!response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndProcessImageAsync: non-success status {response.StatusCode} for {coverUrl}");
                return null;
            }

            // Read bytes
            sw.Restart();
            byte[] originalBytes;
            try
            {
                originalBytes = await response.Content.ReadAsByteArrayAsync();
                if (originalBytes is not { Length: > 0 })
                {
                    return null;
                }
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] ReadAsByteArrayAsync DONE in {sw.ElapsedMilliseconds}ms bytes={originalBytes.Length}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] ReadAsByteArrayAsync ERROR after {sw.ElapsedMilliseconds}ms: {ex}");
                throw;
            }

            // Image decode
            sw.Restart();
            Image? image = null;
            try
            {
                using var ms = new MemoryStream(originalBytes);
                image = Image.FromStream(ms);
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Image.FromStream DONE in {sw.ElapsedMilliseconds}ms");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Image.FromStream ERROR after {sw.ElapsedMilliseconds}ms: {ex}");
                throw;
            }

            // Resize / draw
            sw.Restart();
            try
            {
                using var resized = new Bitmap(size, size);
                using var g = Graphics.FromImage(resized);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, 0, 0, size, size);
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Resize/Draw DONE in {sw.ElapsedMilliseconds}ms");

                // Encode to JPEG
                sw.Restart();
                using var output = new MemoryStream();
                var encoder = ImageCodecInfo.GetImageDecoders()
                    .First(c => c.FormatID == ImageFormat.Jpeg.Guid);

                var encoderParams = new EncoderParameters(1)
                {
                    Param = { [0] = new EncoderParameter(Encoder.Quality, quality) }
                };

                resized.Save(output, encoder, encoderParams);
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] JPEG encode DONE in {sw.ElapsedMilliseconds}ms outputBytes={output.Length}");

                swTotal.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndProcessImageAsync COMPLETED in {swTotal.ElapsedMilliseconds}ms");
                return output.ToArray();
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] Resize/Encode ERROR after {sw.ElapsedMilliseconds}ms: {ex}");
                throw;
            }
        }
        catch
        {
            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] DownloadAndProcessImageAsync FAILED after {swTotal.ElapsedMilliseconds}ms");
            throw;
        }
    }

    [SupportedOSPlatform("windows6.1")]
    private static async Task EmbedArtworkAsync(string filePath, byte[] imageBytes, SemaphoreSlim? semaphore = null)
    {
        var swTotal = Stopwatch.StartNew();
        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] EmbedArtworkAsync START for {filePath}");
        try
        {
            var sw = Stopwatch.StartNew();
            TagLib.File? file = null;
            try
            {
                file = TagLib.File.Create(filePath);
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Create DONE in {sw.ElapsedMilliseconds}ms");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Create ERROR after {sw.ElapsedMilliseconds}ms: {ex}");
                throw;
            }

            try
            {
                var picture = new Picture(imageBytes)
                {
                    Type = PictureType.FrontCover,
                    MimeType = "image/jpeg"
                };

                file.Tag.Pictures = new[] { picture };

                // Save with optional semaphore to limit concurrent network I/O on shared drives
                sw.Restart();
                if (semaphore != null)
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        await Task.Run(() => file.Save());
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }
                else
                {
                    await Task.Run(() => file.Save());
                }
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Save DONE in {sw.ElapsedMilliseconds}ms");

                swTotal.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] EmbedArtworkAsync COMPLETED in {swTotal.ElapsedMilliseconds}ms for {filePath}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib save ERROR after {sw.ElapsedMilliseconds}ms: {ex}");
                throw;
            }
            finally
            {
                try { file?.Dispose(); } catch { }
            }
        }
        finally
        {
            swTotal.Stop();
        }
    }

    [SupportedOSPlatform("windows6.1")]
    private static async Task EmbedArtworkToFileAsync(TagLib.File file, byte[] imageBytes, SemaphoreSlim? semaphore = null)
    {
        var swTotal = Stopwatch.StartNew();
        Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] EmbedArtworkToFileAsync START for {file.Name}");
        try
        {
            var picture = new Picture(imageBytes)
            {
                Type = PictureType.FrontCover,
                MimeType = "image/jpeg"
            };

            file.Tag.Pictures = new[] { picture };

            // Save with optional semaphore to limit concurrent network I/O on shared drives
            // CRITICAL: TagLib.File.Save() completely rewrites the entire MP3 file to disk
            // On network shares, this is dominated by I/O time, not CPU
            // Serializing saves (semaphore=1) prevents network bandwidth thrashing from concurrent writes
            var sw = Stopwatch.StartNew();
            if (semaphore != null)
            {
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] EmbedArtworkToFileAsync: waiting for semaphore...");
                await semaphore.WaitAsync();
                Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] EmbedArtworkToFileAsync: acquired semaphore, starting file.Save()");
                try
                {
                    await Task.Run(() => file.Save());
                }
                finally
                {
                    semaphore.Release();
                }
            }
            else
            {
                await Task.Run(() => file.Save());
            }
            sw.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] TagLib.File.Save DONE in {sw.ElapsedMilliseconds}ms");

            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] EmbedArtworkToFileAsync COMPLETED in {swTotal.ElapsedMilliseconds}ms for {file.Name}");
        }
        catch (Exception ex)
        {
            swTotal.Stop();
            Debug.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [T:{Environment.CurrentManagedThreadId}] EmbedArtworkToFileAsync ERROR after {swTotal.ElapsedMilliseconds}ms: {ex}");
            throw;
        }
    }
}
