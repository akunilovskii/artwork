using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Web;

namespace Artwork.Core.Services;

public sealed class PlayerServer(string name, string configuration, string? source = null)
{
    public string Name { get; } = name;
    private sealed record SavedServer(string Name, string Configuration, string? Source);

    public string? Source { get; } = source;
    public string MaskedAddress
    {
        get
        {
            if (Uri.TryCreate(Source, UriKind.Absolute, out var uri) && uri.Scheme == "https")
                return $"https://{uri.Authority}/••••";
            var outbound = JsonNode.Parse(PlayerProxy.Configuration(configuration, 10809))!["outbounds"]![0]!;
            var settings = outbound["settings"];
            var endpoint = (settings?["vnext"] ?? settings?["servers"]) is JsonArray { Count: > 0 } list
                ? list[0] : settings;
            var host = endpoint?["address"]?.ToString();
            if (Uri.CheckHostName(host) == UriHostNameType.Unknown) return "Адрес не сохранён";
            var port = int.TryParse(endpoint?["port"]?.ToString(), out var value) ? $":{value}" : "";
            return $"{outbound["protocol"]}://••••@{host}{port}";
        }
    }

    public string SaveProfile() => JsonSerializer.Serialize(new SavedServer(Name, configuration, Source));

    public static PlayerServer RestoreProfile(string data)
    {
        var root = JsonNode.Parse(data)!.AsObject();
        if (root["Configuration"] is JsonValue)
        {
            var saved = root.Deserialize<SavedServer>()!;
            return new PlayerServer(saved.Name, saved.Configuration, saved.Source);
        }

        // Older profiles only contain the Xray configuration.
        var name = root["remarks"]?.ToString();
        if (!string.IsNullOrWhiteSpace(name)) return new PlayerServer(name, data);
        var legacy = new PlayerServer("Сохранённый сервер", data);
        return Uri.TryCreate(legacy.MaskedAddress, UriKind.Absolute, out var endpoint)
            ? new PlayerServer(endpoint.Host, data)
            : legacy;
    }

    public string ExportConfiguration() => configuration;
    public Task<PlayerProxy> ConnectAsync() => PlayerProxy.StartAsync(configuration);
    public override string ToString() => Name;
}

public static class PlayerSubscription
{
    private static readonly HttpClient Client = new(new HttpClientHandler { UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 4 * 1024 * 1024
    };

    public static async Task<List<PlayerServer>> LoadAsync(string address)
    {
        if (address.Trim().StartsWith("vless://", StringComparison.OrdinalIgnoreCase)) return Parse(address, address.Trim());
        if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out var url) || url.Scheme != "https")
            throw new FormatException();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("Artwork/1.0");
        using var response = await Client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsStringAsync(), address.Trim());
    }

    public static List<PlayerServer> Parse(string text, string? source = null)
    {
        text = text.Trim().TrimStart('\uFEFF');
        var servers = new List<PlayerServer>();
        if (!text.StartsWith('{') && !text.StartsWith('[') && !text.Contains("://"))
        {
            var encoded = text.Replace('-', '+').Replace('_', '/').Replace("\r", "").Replace("\n", "");
            text = Encoding.UTF8.GetString(Convert.FromBase64String(encoded.PadRight((encoded.Length + 3) / 4 * 4, '='))).Trim();
        }
        if (text.StartsWith('{') || text.StartsWith('['))
        {
            var root = JsonNode.Parse(text);
            IEnumerable<JsonNode?> profiles = root is JsonArray array ? array : [root];
            foreach (var profile in profiles.OfType<JsonObject>())
            {
                var config = profile.ToJsonString();
                try { PlayerProxy.Configuration(config, 10809); }
                catch (FormatException) { continue; }
                servers.Add(new PlayerServer(profile["remarks"]?.ToString() ?? $"Server {servers.Count + 1}", config, source));
            }
        }
        else
        {
            foreach (var line in text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Uri.TryCreate(line, UriKind.Absolute, out var uri) || uri.Scheme != "vless" ||
                    uri.Port < 1 || string.IsNullOrEmpty(uri.UserInfo)) continue;
                var config = Vless(uri);
                if (config == null) continue;
                var name = uri.Fragment.Length > 1 ? Uri.UnescapeDataString(uri.Fragment[1..]) : $"Server {servers.Count + 1}";
                servers.Add(new PlayerServer(name, config, source));
            }
        }
        return servers;
    }

    private static string? Vless(Uri uri)
    {
        var query = HttpUtility.ParseQueryString(uri.Query);
        var security = query["security"] ?? "none";
        var network = query["type"] ?? "tcp";
        var stream = new JsonObject { ["network"] = network, ["security"] = security };
        var host = query["host"] ?? uri.Host;
        var sni = query["sni"] ?? host;
        var path = query["path"] ?? "/";
        if (security == "reality")
            stream["realitySettings"] = JsonSerializer.SerializeToNode(new
            {
                serverName = sni, fingerprint = query["fp"] ?? "chrome", publicKey = query["pbk"],
                shortId = query["sid"] ?? "", spiderX = query["spx"] ?? "/"
            });
        else if (security == "tls")
            stream["tlsSettings"] = JsonSerializer.SerializeToNode(new
            {
                serverName = sni, fingerprint = query["fp"] ?? "chrome", alpn = query["alpn"]?.Split(',')
            });
        else if (security != "none") return null;
        switch (network)
        {
            case "tcp": case "raw": break;
            case "ws": stream["wsSettings"] = JsonSerializer.SerializeToNode(new { path, host }); break;
            case "xhttp": stream["xhttpSettings"] = JsonSerializer.SerializeToNode(new { host, path, mode = query["mode"] ?? "auto" }); break;
            case "grpc": stream["grpcSettings"] = JsonSerializer.SerializeToNode(new { serviceName = query["serviceName"] ?? "" }); break;
            default: return null;
        }
        var user = new { id = Uri.UnescapeDataString(uri.UserInfo), encryption = query["encryption"] ?? "none", flow = query["flow"] ?? "" };
        var server = new { address = uri.Host, port = uri.Port, users = new[] { user } };
        return JsonSerializer.Serialize(new { protocol = "vless", settings = new { vnext = new[] { server } }, streamSettings = stream });
    }
}
