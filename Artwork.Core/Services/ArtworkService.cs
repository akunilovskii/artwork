using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Artwork.Core.Services;

public interface IArtworkService
{
    Task<byte[]?> DownloadJpegAsync(string url, int size, int quality, CancellationToken cancellationToken);
}

public sealed class ArtworkService(HttpClient client) : IArtworkService
{
    public async Task<byte[]?> DownloadJpegAsync(string url, int size, int quality, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(url, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) return null;

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        if (stream.CanSeek && stream.Length == 0) return null;
        using var source = Image.FromStream(stream);
        using var resized = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(resized))
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(source, 0, 0, size, size);
        }

        using var output = new MemoryStream();
        var encoder = ImageCodecInfo.GetImageEncoders().First(codec => codec.FormatID == ImageFormat.Jpeg.Guid);
        using var options = new EncoderParameters(1);
        options.Param[0] = new EncoderParameter(Encoder.Quality, (long)quality);
        resized.Save(output, encoder, options);
        return output.ToArray();
    }
}
