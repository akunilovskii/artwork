using System.IO;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Text.Json;
using Artwork.Core.Configuration;

namespace Artwork.Win.Services;

public interface ISettingsStore
{
    AppSettings Current { get; }
    event EventHandler? SettingsChanged;
    AppSettings Load();
    void Save();
    void SaveState();
}

public sealed class SettingsStore(JsonSerializerOptions jsonOptions) : ISettingsStore
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork");
    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

    public AppSettings Current { get; private set; } = new();
    public event EventHandler? SettingsChanged;

    public AppSettings Load()
    {
        var migrating = !File.Exists(SettingsPath);
        var source = migrating ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Artwork", "settings.json") : SettingsPath;
        if (File.Exists(source))
        {
            var json = File.ReadAllText(source);
            Current = JsonSerializer.Deserialize<AppSettings>(json, jsonOptions) ?? throw new InvalidDataException();
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("ProtectedYouTube", out var credentials))
            {
                var data = ProtectedData.Unprotect(credentials.GetBytesFromBase64(), null, DataProtectionScope.CurrentUser);
                var fields = JsonSerializer.Deserialize<string[]>(data)!;
                Current.YouTubeClientSecret = fields[0];
                Current.YouTubeRefreshToken = fields[1];
            }
            if (string.IsNullOrWhiteSpace(Current.AlbumName) && document.RootElement.TryGetProperty("DefaultAlbum", out var album))
                Current.AlbumName = album.GetString() ?? "Russian Indie";
        }

        if (migrating)
        {
            var appearance = Path.Combine(SettingsDirectory, "Appearance.txt");
            var window = Path.Combine(SettingsDirectory, "WindowSize.json");
            if (File.Exists(appearance)) Current.Appearance = File.ReadAllText(appearance).Trim();
            if (File.Exists(window))
            {
                try { Current.Window = JsonSerializer.Deserialize<WindowSize>(File.ReadAllText(window)); }
                catch (JsonException) { Current.Window = null; }
            }
            SaveState();
        }
        return Current;
    }

    public void SaveState()
    {
        if (Environment.GetCommandLineArgs().Contains("--preview")) return;
        Directory.CreateDirectory(SettingsDirectory);
        var state = JsonSerializer.SerializeToNode(Current, jsonOptions)!.AsObject();
        state.Remove(nameof(Current.YouTubeClientSecret));
        state.Remove(nameof(Current.YouTubeRefreshToken));
        var credentials = JsonSerializer.SerializeToUtf8Bytes(new[] { Current.YouTubeClientSecret, Current.YouTubeRefreshToken });
        state["ProtectedYouTube"] = Convert.ToBase64String(ProtectedData.Protect(credentials, null, DataProtectionScope.CurrentUser));
        File.WriteAllText(SettingsPath + ".tmp", state.ToJsonString(jsonOptions));
        File.Move(SettingsPath + ".tmp", SettingsPath, true);
    }

    public void Save()
    {
        SaveState();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }
}
