using System.Linq;

namespace Artwork.Services;

public interface IReportService
{
    Task InitializeReportAsync();
    Task AddMissingArtworkEntryAsync(string artist, string title);
    Task AddSpotifyNotFoundEntryAsync(string artist, string title);
    Task AddErrorEntryAsync(string filePath, string error);
    Task FinalizeReportAsync();
    Task OpenReportAsync();
}

public class HtmlReportService : IReportService
{
    private readonly string htmlPath;

    private readonly List<(string artist, string title)> missingArtwork = new();
    private readonly List<(string artist, string title)> spotifyNotFound = new();
    private readonly List<(string file, string error)> errors = new();

    public HtmlReportService(string htmlPath)
    {
        this.htmlPath = htmlPath;
    }

    public Task InitializeReportAsync()
    {
        // No-op: we build the whole HTML at Finalize to allow multiple sections
        missingArtwork.Clear();
        spotifyNotFound.Clear();
        errors.Clear();
        return Task.CompletedTask;
    }

    public Task AddMissingArtworkEntryAsync(string artist, string title)
    {
        missingArtwork.Add((artist, title));
        return Task.CompletedTask;
    }

    public Task AddSpotifyNotFoundEntryAsync(string artist, string title)
    {
        spotifyNotFound.Add((artist, title));
        return Task.CompletedTask;
    }

    public Task AddErrorEntryAsync(string filePath, string error)
    {
        errors.Add((filePath, error));
        return Task.CompletedTask;
    }

    public async Task FinalizeReportAsync()
    {
        // Switched to a light theme for better readability in all viewers.
        var css = @"/* Minimal Spotify-like styling (light theme) */
:root { --bg:#ffffff; --fg:#111111; --muted:#555555; --accent:#1db954; --card:#f7f7f7; }
*{box-sizing:border-box}
body{margin:0;font-family:Inter,Segoe UI,Roboto,Helvetica,Arial,sans-serif;background:var(--bg);color:var(--fg;)}
header{padding:24px 32px;border-bottom:1px solid #e5e5e5;display:flex;align-items:center;gap:12px;background:#fff}
header .dot{width:12px;height:12px;border-radius:50%;background:var(--accent)}
main{padding:24px 32px;max-width:1000px;margin:0 auto}
section{margin-bottom:28px}
h2{font-size:18px;margin:0 0 12px 0;color:#111}
.card{background:var(--card);border:1px solid #eaeaea;border-radius:10px;padding:12px}
.list{list-style:none;margin:0;padding:0;display:grid;grid-template-columns:repeat(auto-fill,minmax(280px,1fr));gap:8px}
.item{padding:10px 12px;border-radius:8px;background:#fcfcfc;border:1px solid #ececec}
.meta{color:var(--muted);font-size:12px;margin-bottom:8px}
.badge{display:inline-block;font-size:11px;padding:4px 8px;border-radius:999px;background:#fff;border:1px solid #dcdcdc;color:#0f5132}
a{color:#0a7a3d;text-decoration:none}
a:hover{color:#075e2f}
.footer{padding:16px 32px;color:var(--muted);font-size:12px;border-top:1px solid #e5e5e5;background:#fff}
";

        using var writer = new StreamWriter(htmlPath, append: false);
        await writer.WriteLineAsync("<html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1'>");
        await writer.WriteLineAsync("<title>Media Report</title><style>" + css + "</style></head><body>");
        await writer.WriteLineAsync("<header><div class='dot'></div><h1 style='font-size:20px;margin:0'>Library sync report</h1></header>");
        await writer.WriteLineAsync("<main>");

        // Missing artwork section
        await writer.WriteLineAsync($"<section><div class='meta'>Missing artwork: {missingArtwork.Count}</div><div class='card'><ul class='list'>");
        foreach (var (artist, title) in missingArtwork.OrderBy(x => x.artist).ThenBy(x => x.title))
        {
            var query = Uri.EscapeDataString($"{artist} - {title}");
            var link = $"https://music.apple.com/us/search?term={query}";
            await writer.WriteLineAsync($"<li class='item'><div><strong>{Escape(artist)}</strong> – {Escape(title)}</div><div class='meta'>Try search on Apple Music</div><div><a href='{link}' target='_blank' class='badge'>Search</a></div></li>");
        }
        await writer.WriteLineAsync("</ul></div></section>");

        // Spotify not found section
        await writer.WriteLineAsync($"<section><div class='meta'>Not found on Spotify: {spotifyNotFound.Count}</div><div class='card'><ul class='list'>");
        foreach (var (artist, title) in spotifyNotFound.OrderBy(x => x.artist).ThenBy(x => x.title))
        {
            var q = Uri.EscapeDataString($"{artist} {title}");
            var link = $"https://open.spotify.com/search/{q}";
            await writer.WriteLineAsync($"<li class='item'><div><strong>{Escape(artist)}</strong> – {Escape(title)}</div><div class='meta'>No match found via API</div><div><a href='{link}' target='_blank' class='badge'>Search on Spotify</a></div></li>");
        }
        await writer.WriteLineAsync("</ul></div></section>");

        // Errors section (optional)
        if (errors.Count > 0)
        {
            await writer.WriteLineAsync($"<section><div class='meta'>Errors: {errors.Count}</div><div class='card'><ul class='list'>");
            foreach (var (file, err) in errors)
            {
                await writer.WriteLineAsync($"<li class='item'><div style='word-break:break-all'>{Escape(file)}</div><div class='meta'>{Escape(err)}</div></li>");
            }
            await writer.WriteLineAsync("</ul></div></section>");
        }

        await writer.WriteLineAsync("</main><div class='footer'>Generated at " + DateTime.Now.ToString("u") + "</div></body></html>");
        await writer.FlushAsync();
    }

    public Task OpenReportAsync()
    {
        try
        {
            using var process = new System.Diagnostics.Process();
            process.StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = htmlPath,
                UseShellExecute = true
            };
            process.Start();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to open HTML report: {ex.Message}");
        }
        return Task.CompletedTask;
    }

    private static string Escape(string? s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return System.Net.WebUtility.HtmlEncode(s);
    }
}