using System.Buffers.Binary;
using System.Diagnostics;
using Artwork.Core.Models;

namespace Artwork.Core.Services;

public sealed record AudioExportResult(string Message, string? SavedPath = null, bool HasCover = false);

public static class AudioExport
{
    // DASH segment index for an ordinary unencrypted AAC track.
    public static int Duration(ReadOnlySpan<byte> data)
    {
        var index = data.IndexOf("sidx"u8);
        if (index < 4 || index + 36 > data.Length) return 0;
        var init = data[..index];
        if (init.IndexOf("mp4a"u8) < 0 || init.IndexOf("enca"u8) >= 0 || init.IndexOf("pssh"u8) >= 0) return 0;
        var box = data[index..];
        var scale = BinaryPrimitives.ReadUInt32BigEndian(box[12..]);
        var start = box[4] == 0 ? 28 : 36;
        var count = BinaryPrimitives.ReadUInt16BigEndian(box[(start - 2)..]);
        if (scale == 0 || start + 12 * count > box.Length) return 0;
        long total = 0;
        for (int i = 0; i < count; i++)
            total += BinaryPrimitives.ReadUInt32BigEndian(box[(start + i * 12 + 4)..]);
        return (int)Math.Round((double)total / scale);
    }

    internal static (int Number, string Path, bool Exists) Destination(string folder, MotherlandTrack track)
    {
        if (!Path.IsPathFullyQualified(folder) || !Directory.Exists(folder))
            throw new InvalidDataException("Выбери доступную папку музыки в настройках.");
        var name = $"{track.Artist} - {track.Title}";
        foreach (var invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
        name = name.Trim().TrimEnd('.');
        var number = 1;
        foreach (var file in Directory.EnumerateFiles(folder, "*.mp3"))
        {
            if (file.EndsWith(" - " + name + ".mp3", StringComparison.OrdinalIgnoreCase))
                return (0, file, true);
            if (int.TryParse(Path.GetFileName(file).Split(' ')[0], out int n)) number = Math.Max(number, n + 1);
        }
        return (number, Path.Combine(folder, $"{number:00} - {name}.mp3"), false);
    }

    public static async Task<AudioExportResult> PrepareAsync(byte[] data, MotherlandTrack track, bool save, string folder, byte[]? cover)
    {
        if (track.Seconds <= 0 || Math.Abs(Duration(data) - track.Seconds) > 2)
            throw new InvalidDataException("Длительность не совпала с записью VK.");
        var (number, path, exists) = Destination(folder, track);
        if (save && exists) return new("Уже сохранено: " + Path.GetFileName(path));
        var encoded = await ConvertAsync(data, ["-f", "mp4"], [
            "-map", "0:a:0", "-map_metadata", "-1", "-c:a", "libmp3lame", "-b:a", "320k",
            "-metadata", "artist=" + track.Artist, "-metadata", "title=" + track.Title,
            "-metadata", "album=" + new DirectoryInfo(folder).Name, "-metadata", "album_artist=Various Artists",
            "-metadata", "track=" + number, "-id3v2_version", "3", "-f", "mp3", "pipe:1"]);
        var seconds = encoded.Length / 40000.0;
        if (Math.Abs(seconds - track.Seconds) > 2)
            throw new InvalidDataException("Запись неполная. Файл не сохранён.");
        if (cover != null) encoded = EmbedCover(encoded, cover);
        await ConvertAsync(encoded, ["-f", "mp3"], ["-map", "0:a:0", "-f", "null", "-"]);
        if (!save) return new($"MP3 320 kbps, {seconds:F1} s, decoded successfully, cover: {cover?.Length ?? 0} bytes");
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await output.WriteAsync(encoded);
        return new(cover == null ? "MP3 без обложки" : "MP3 сохранён", path, cover != null);
    }

    internal static byte[] EmbedCover(byte[] mp3, byte[] cover)
    {
        // Only replace the ID3v2 tag. The encoded audio frames stay byte-for-byte intact.
        var header = new TagLib.Id3v2.Header(new TagLib.ByteVector(mp3, 10));
        int start = checked((int)header.CompleteTagSize);
        if (start < 10 || start >= mp3.Length) throw new InvalidDataException("Не удалось прочитать теги MP3.");
        var tag = new TagLib.Id3v2.Tag(new TagLib.ByteVector(mp3, start));
        var mime = cover switch
        {
            [0xff, 0xd8, 0xff, ..] => "image/jpeg",
            [137, 80, 78, 71, 13, 10, 26, 10, ..] => "image/png",
            _ => throw new InvalidDataException("Неизвестный формат обложки.")
        };
        var picture = new TagLib.Picture(cover) { Type = TagLib.PictureType.FrontCover, MimeType = mime };
        tag.Pictures = [picture];
        var metadata = tag.Render().Data;
        var result = new byte[metadata.Length + mp3.Length - start];
        metadata.CopyTo(result, 0);
        mp3.AsSpan(start).CopyTo(result.AsSpan(metadata.Length));
        return result;
    }

    private static async Task<byte[]> ConvertAsync(byte[] data, string[] input, string[] output)
    {
        var info = new ProcessStartInfo("ffmpeg.exe")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var arg in new[] { "-nostdin", "-v", "error", "-xerror", "-protocol_whitelist", "pipe" }
                     .Concat(input).Concat(["-i", "pipe:0"]).Concat(output))
            info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        using var registration = timeout.Token.Register(() => { if (!process.HasExited) process.Kill(); });
        using var buffer = new MemoryStream();
        var read = process.StandardOutput.BaseStream.CopyToAsync(buffer);
        var errors = process.StandardError.ReadToEndAsync();
        try { await process.StandardInput.BaseStream.WriteAsync(data); }
        finally { process.StandardInput.Close(); }
        await Task.WhenAll(read, errors, process.WaitForExitAsync());
        if (process.ExitCode != 0) throw new InvalidDataException("FFmpeg не смог проверить аудиозапись.");
        return buffer.ToArray();
    }
}
