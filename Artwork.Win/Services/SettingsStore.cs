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
    public AppSettings Current { get; private set; } = new();
    public event EventHandler? SettingsChanged;

    public AppSettings Load()
    {
        var migrating = !File.Exists(AppPaths.Settings);
        var source = migrating ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Artwork", "settings.json") : AppPaths.Settings;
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
        }

        if (migrating)
        {
            var appearance = Path.Combine(AppPaths.Root, "Appearance.txt");
            var window = Path.Combine(AppPaths.Root, "WindowSize.json");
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
        Directory.CreateDirectory(AppPaths.Root);
        var state = JsonSerializer.SerializeToNode(Current, jsonOptions)!.AsObject();
        state.Remove(nameof(Current.YouTubeClientSecret));
        state.Remove(nameof(Current.YouTubeRefreshToken));
        var credentials = JsonSerializer.SerializeToUtf8Bytes(new[] { Current.YouTubeClientSecret, Current.YouTubeRefreshToken });
        state["ProtectedYouTube"] = Convert.ToBase64String(ProtectedData.Protect(credentials, null, DataProtectionScope.CurrentUser));
        File.WriteAllText(AppPaths.Settings + ".tmp", state.ToJsonString(jsonOptions));
        File.Move(AppPaths.Settings + ".tmp", AppPaths.Settings, true);
    }

    public void Save()
    {
        SaveState();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }
}
