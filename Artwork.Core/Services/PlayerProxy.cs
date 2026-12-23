using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Artwork.Core.Services;

public sealed class PlayerProxy : IDisposable
{
    private readonly Process _process;
    public int Port { get; }

    public event EventHandler Exited
    {
        add { _process.Exited += value; _process.EnableRaisingEvents = true; }
        remove => _process.Exited -= value;
    }

    private PlayerProxy(Process process, int port)
    {
        _process = process;
        Port = port;
    }

    public static string Configuration(string input, int port)
    {
        input = input.Trim();
        if (input.StartsWith("xray://", StringComparison.OrdinalIgnoreCase))
        {
            var encoded = Uri.UnescapeDataString(input[7..].Split('#')[0]);
            if (encoded.StartsWith('{')) input = encoded;
            else
            {
                encoded = encoded.Replace('-', '+').Replace('_', '/');
                input = Encoding.UTF8.GetString(Convert.FromBase64String(encoded.PadRight((encoded.Length + 3) / 4 * 4, '=')));
            }
        }
        var root = JsonNode.Parse(input) as JsonObject ?? throw new FormatException();
        var servers = root["outbounds"] is JsonArray list ? list.AsEnumerable() : [root];
        var outbound = servers.OfType<JsonObject>().FirstOrDefault(item =>
            item["protocol"]?.GetValue<string>() is "vless" or "vmess" or "trojan" or "shadowsocks" or "socks" or "http")
            ?? throw new FormatException();

        // Use only the server definition. The player owns the listener, routing and logging.
        return JsonSerializer.Serialize(new
        {
            log = new { loglevel = "none" },
            inbounds = new[] { new { listen = "127.0.0.1", port, protocol = "http" } },
            outbounds = new[] { new
            {
                protocol = outbound["protocol"], settings = outbound["settings"], streamSettings = outbound["streamSettings"]
            } }
        });
    }

    public static async Task<PlayerProxy> StartAsync(string input)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "FlyFrogLLC", "Happ", "core", "xray.exe");
        if (!File.Exists(path)) throw new FileNotFoundException("Install Happ for Windows first.");
        int port;
        using (var listener = new TcpListener(IPAddress.Loopback, 0))
        {
            listener.Start();
            port = ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        var configuration = Configuration(input, port);
        var start = new ProcessStartInfo(path, "run -format json -c stdin:")
        {
            WorkingDirectory = Path.GetDirectoryName(path)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            StandardInputEncoding = new UTF8Encoding(false),
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        var process = Process.Start(start) ?? throw new InvalidOperationException();
        var proxy = new PlayerProxy(process, port);
        try
        {
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.StandardInput.WriteAsync(configuration);
            process.StandardInput.Close();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, port, timeout.Token);
            if (process.HasExited) throw new InvalidOperationException();
            return proxy;
        }
        catch
        {
            proxy.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        try { if (!_process.HasExited) _process.Kill(); }
        catch (InvalidOperationException) { }
        finally { _process.Dispose(); }
    }
}
