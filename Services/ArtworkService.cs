using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using TagLib;

namespace Artwork.Services;

public interface IArtworkService
{
    Task DownloadAndEmbedArtworkAsync(string coverUrl, string filePath, int size = 500, int quality = 70);
}

public class ArtworkService : IArtworkService
{
    private readonly HttpClient httpClient;

    public ArtworkService(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    public async Task DownloadAndEmbedArtworkAsync(string coverUrl, string filePath, int size = 500, int quality = 70)
    {
        var imageBytes = await DownloadAndProcessImageAsync(coverUrl, size, quality);
        if (imageBytes == null)
            return;

        await EmbedArtworkAsync(filePath, imageBytes);
    }

    private async Task<byte[]> DownloadAndProcessImageAsync(string coverUrl, int size, int quality)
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

    private async Task EmbedArtworkAsync(string filePath, byte[] imageBytes)
    {
        var file = TagLib.File.Create(filePath);
        var picture = new Picture(new TagLib.ByteVector(imageBytes))
        {
            Type = PictureType.FrontCover,
            MimeType = "image/jpeg"
        };
        
        file.Tag.Pictures = new IPicture[] { picture };
        await Task.Run(() => file.Save());
    }
}