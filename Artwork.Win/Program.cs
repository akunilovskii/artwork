using System.Text.Json;
using Artwork.Core.Configuration;
using Artwork.Core.Services;
using Artwork.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Artwork.Win;

static class Program
{
    private static readonly JsonSerializerOptions DeserializeOptions = new ()
  {
        PropertyNameCaseInsensitive = true,
     ReadCommentHandling = JsonCommentHandling.Skip,
      AllowTrailingCommas = true
    };

    private static readonly JsonSerializerOptions SerializeOptions = new ()
    {
  WriteIndented = true
    };

    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();

        var settings = LoadSettings();
        var serviceProvider = ConfigureServices(settings);
  var mainForm = new Form1(serviceProvider, SerializeOptions);
        Application.Run(mainForm);
    }

    internal static string GetSettingsPath()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Artwork");
        Directory.CreateDirectory(dir);
      return Path.Combine(dir, "settings.json");
    }

    internal static AppSettings LoadSettings()
    {
   var path = GetSettingsPath();

        if (File.Exists(path))
      {
            try
            {
           var json = File.ReadAllText(path);
     
   // Parse as JsonDocument to handle migration from old property names
           using var doc = JsonDocument.Parse(json);
     var root = doc.RootElement;
      
    var settings = JsonSerializer.Deserialize<AppSettings>(json, DeserializeOptions);
          if (settings != null)
             {
  bool needsSave = false;
      
        // Migrate old DefaultAlbum property to AlbumName if needed
        if (string.IsNullOrEmpty(settings.AlbumName) && 
         root.TryGetProperty("DefaultAlbum", out var oldAlbum))
   {
              var albumValue = oldAlbum.GetString();
 if (!string.IsNullOrEmpty(albumValue))
  {
                settings.AlbumName = albumValue;
         needsSave = true;
            }
    }
    
       // Ensure AlbumName has a default value if still empty
   if (string.IsNullOrEmpty(settings.AlbumName))
            {
     settings.AlbumName = "Russian Indie";
     needsSave = true;
   }
      
       // Save migrated settings if needed
             if (needsSave)
          {
            var migratedJson = JsonSerializer.Serialize(settings, SerializeOptions);
      File.WriteAllText(path, migratedJson);
               }
         
                 return settings;
  }
 }
            catch { /* fallback to defaults */ }
     }

     var defaults = new AppSettings();
 try
        {
      var json = JsonSerializer.Serialize(defaults, SerializeOptions);
            File.WriteAllText(path, json);
        }
   catch { /* ignore */ }
    return defaults;
    }

    private static ServiceProvider ConfigureServices(AppSettings settings)
    {
        var services = new ServiceCollection();

        // Register the static JsonSerializerOptions instances for reuse
        services.AddSingleton(SerializeOptions);

        services.AddSingleton(settings);
        services.AddHttpClient();
 // Use transient so each scan gets the latest settings values
        services.AddTransient<ITrackMetadataService>(sp =>
        {
            var currentSettings = sp.GetRequiredService<AppSettings>();
          return new TrackMetadataService(currentSettings.AlbumName, currentSettings.FilenamePattern);
        });
 services.AddSingleton<IArtworkService, ArtworkService>();

        // Register Spotify service if enabled (for artwork lookup too)
  if (settings.SpotifyEnabled && 
     !string.IsNullOrEmpty(settings.SpotifyClientId) &&
            !string.IsNullOrEmpty(settings.SpotifyRefreshToken))
        {
  services.AddSingleton<ISpotifyService>(sp => new SpotifyService(
       sp.GetRequiredService<HttpClient>(),
    settings.SpotifyClientId,
       settings.SpotifyClientSecret,
     settings.SpotifyRefreshToken,
   settings.SpotifyPlaylistId));
       services.AddSingleton<ISpotifyAuthService>(sp => new SpotifyAuthService(
  sp.GetRequiredService<HttpClient>(),
                settings));
      
            // Use Spotify for artwork lookup when available
          services.AddSingleton<IArtworkLookupService>(sp =>
            {
          var spotify = sp.GetRequiredService<ISpotifyService>();
        return new SpotifyArtworkLookupAdapter(spotify);
            });
        }
        else
        {
    // Fallback to iTunes when Spotify is not configured
     services.AddSingleton<IArtworkLookupService, ArtworkLookupService>();
        }

        return services.BuildServiceProvider();
    }
}