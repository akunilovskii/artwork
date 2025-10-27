using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Artwork.Core.Services;

public interface IReportService
{
    Task InitializeReportAsync();
    Task AddMissingArtworkEntryAsync(string artist, string title);
    Task AddSpotifyNotFoundEntryAsync(string artist, string title);
    Task AddErrorEntryAsync(string filePath, string error);
    Task FinalizeReportAsync();
    Task OpenReportAsync();
    ReportData GetReportData();
    string GenerateHtml(ReportData data);
}

public class ReportData
{
    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = DateTime.Now.ToString("u");

    [JsonPropertyName("missingArtwork")]
    public List<ReportEntry> MissingArtwork { get; set; } = [];

    [JsonPropertyName("spotifyNotFound")]
    public List<ReportEntry> SpotifyNotFound { get; set; } = [];

    [JsonPropertyName("errors")]
    public List<ErrorEntry> Errors { get; set; } = [];
}

public class ReportEntry
{
    [JsonPropertyName("artist")]
    public string Artist { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;
}

public class ErrorEntry
{
    [JsonPropertyName("file")]
    public string File { get; set; } = string.Empty;

    [JsonPropertyName("error")]
    public string Error { get; set; } = string.Empty;
}

public class HtmlReportService : IReportService
{
    private readonly ReportData _reportData = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public Task InitializeReportAsync()
    {
        _reportData.MissingArtwork.Clear();
        _reportData.SpotifyNotFound.Clear();
        _reportData.Errors.Clear();
        return Task.CompletedTask;
    }

    public Task AddMissingArtworkEntryAsync(string artist, string title)
    {
        _reportData.MissingArtwork.Add(new ReportEntry { Artist = artist, Title = title });
        return Task.CompletedTask;
    }

    public Task AddSpotifyNotFoundEntryAsync(string artist, string title)
    {
        _reportData.SpotifyNotFound.Add(new ReportEntry { Artist = artist, Title = title });
        return Task.CompletedTask;
    }

    public Task AddErrorEntryAsync(string filePath, string error)
    {
        _reportData.Errors.Add(new ErrorEntry { File = filePath, Error = error });
        return Task.CompletedTask;
    }

    public Task FinalizeReportAsync()
    {
        // No-op: report data is kept in memory and generated on demand
        return Task.CompletedTask;
    }

    public Task OpenReportAsync()
    {
        // Not used when displaying in embedded browser
        return Task.CompletedTask;
    }

    public ReportData GetReportData()
    {
        return _reportData;
    }

    public string GenerateHtml(ReportData data)
    {
        var css = @"/* Minimal Spotify-like styling (light theme) */
:root { --bg:#ffffff; --fg:#111111; --muted:#555555; --accent:#1db954; --card:#f7f7f7; }
*{box-sizing:border-box}
body{margin:0;font-family:Inter,Segoe UI,Roboto,Helvetica,Arial,sans-serif;background:var(--bg);color:var(--fg)}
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

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("<html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1'>");
        sb.AppendLine("<title>Media Report</title><style>" + css + "</style></head><body>");
        sb.AppendLine("<header><div class='dot'></div><h1 style='font-size:20px;margin:0'>Library sync report</h1></header>");
        sb.AppendLine("<main>");

        // Missing artwork section
        sb.AppendLine($"<section><div class='meta'>Missing artwork: {data.MissingArtwork.Count}</div><div class='card'><ul class='list'>");
        foreach (var repEntry in data.MissingArtwork.OrderBy(x => x.Artist).ThenBy(x => x.Title))
        {
            var query = Uri.EscapeDataString($"{repEntry.Artist} - {repEntry.Title}");
            var link = $"https://music.apple.com/us/search?term={query}";
            sb.AppendLine($"<li class='item'><div><strong>{Escape(repEntry.Artist)}</strong> – {Escape(repEntry.Title)}</div><div class='meta'>Try search on Apple Music</div><div><a href='{link}' target='_blank' class='badge'>Search</a></div></li>");
        }
        sb.AppendLine("</ul></div></section>");

        // Spotify not found section
        sb.AppendLine($"<section><div class='meta'>Not found on Spotify: {data.SpotifyNotFound.Count}</div><div class='card'><ul class='list'>");
        foreach (var repEntry in data.SpotifyNotFound.OrderBy(x => x.Artist).ThenBy(x => x.Title))
        {
            var q = Uri.EscapeDataString($"{repEntry.Artist} {repEntry.Title}");
            var link = $"https://open.spotify.com/search/{q}";
            sb.AppendLine($"<li class='item'><div><strong>{Escape(repEntry.Artist)}</strong> – {Escape(repEntry.Title)}</div><div class='meta'>No match found via API</div><div><a href='{link}' target='_blank' class='badge'>Search on Spotify</a></div></li>");
        }
        sb.AppendLine("</ul></div></section>");

        // Errors section
        if (data.Errors.Count > 0)
        {
            sb.AppendLine($"<section><div class='meta'>Errors: {data.Errors.Count}</div><div class='card'><ul class='list'>");
            foreach (var errEntry in data.Errors)
            {
                sb.AppendLine($"<li class='item'><div style='word-break:break-all'>{Escape(errEntry.File)}</div><div class='meta'>{Escape(errEntry.Error)}</div></li>");
            }
            sb.AppendLine("</ul></div></section>");
        }

        sb.AppendLine("</main><div class='footer'>Generated at " + DateTime.Now.ToString("u") + "</div></body></html>");
        return sb.ToString();
    }

    private static string Escape(string? s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return System.Net.WebUtility.HtmlEncode(s);
    }
}
