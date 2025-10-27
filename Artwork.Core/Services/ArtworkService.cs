using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using TagLib;

namespace Artwork.Core.Services;

public interface IArtworkService
{
    Task DownloadAndEmbedArtworkAsync(string coverUrl, string filePath, int size = 500, int quality = 70);
}

public class ArtworkService(HttpClient httpClient) : IArtworkService
{
    private readonly HttpClient httpClient = httpClient;

    public async Task DownloadAndEmbedArtworkAsync(string coverUrl, string filePath, int size = 500, int quality = 70)
    {
        var imageBytes = await DownloadAndProcessImageAsync(coverUrl, size, quality);
        if (imageBytes == null)
            return;

        await EmbedArtworkAsync(filePath, imageBytes);
    }

    [SupportedOSPlatform("windows6.1")]
    private async Task<byte[]?> DownloadAndProcessImageAsync(string coverUrl, int size, int quality)
    {
        var response = await httpClient.GetAsync(coverUrl);
        if (!response.IsSuccessStatusCode)
            return null;

        var originalBytes = await response.Content.ReadAsByteArrayAsync();

        using var ms = new MemoryStream(originalBytes);
        using var image = Image.FromStream(ms);
        using var resized = new Bitmap(size, size);
        using var g = Graphics.FromImage(resized);
        
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(image, 0, 0, size, size);

        using var output = new MemoryStream();
        var encoder = ImageCodecInfo.GetImageDecoders()
            .First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        
        var encoderParams = new EncoderParameters(1)
        {
            Param = { [0] = new EncoderParameter(Encoder.Quality, quality) }
        };
        
        resized.Save(output, encoder, encoderParams);
        return output.ToArray();
    }

    [SupportedOSPlatform("windows6.1")]
    private static async Task EmbedArtworkAsync(string filePath, byte[] imageBytes)
    {
        var file = TagLib.File.Create(filePath);
        var picture = new Picture([..imageBytes])
        {
            Type = PictureType.FrontCover,
            MimeType = "image/jpeg"
        };
        
        file.Tag.Pictures = [ picture ];
        await Task.Run(() => file.Save());
    }
}
