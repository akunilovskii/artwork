using System.IO;
using System.Text.Json;
using Artwork.Core.Configuration;

namespace Artwork.Win.Services;

public interface ISettingsStore
{
    AppSettings Current { get; }
    event EventHandler? SettingsChanged;
    AppSettings Load();
    void Save();
}

public sealed class SettingsStore(JsonSerializerOptions jsonOptions) : ISettingsStore
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Artwork");
    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

    public AppSettings Current { get; private set; } = new();
    public event EventHandler? SettingsChanged;

    public AppSettings Load()
    {
        if (File.Exists(SettingsPath))
        {
            try
            {
                var json = File.ReadAllText(SettingsPath);
                Current = JsonSerializer.Deserialize<AppSettings>(json, jsonOptions) ?? new AppSettings();
                using var document = JsonDocument.Parse(json);
                if (string.IsNullOrWhiteSpace(Current.AlbumName) &&
                    document.RootElement.TryGetProperty("DefaultAlbum", out var legacyAlbum))
                {
                    Current.AlbumName = legacyAlbum.GetString() ?? "Russian Indie";
                    Save();
                }

                return Current;
            }
            catch
            {
                // Invalid settings fall back to known-safe defaults.
            }
        }

        Current = new AppSettings();
        Save();
        return Current;
    }

    public void Save()
    {
        Directory.CreateDirectory(SettingsDirectory);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(Current, jsonOptions));
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }
}
