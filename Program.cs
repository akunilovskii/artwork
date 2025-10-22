using Artwork.Configuration;
using Artwork.Services;
using Microsoft.Extensions.DependencyInjection;

class Program
{
    static async Task Main()
    {
        var settings = new AppSettings();

        var services = ConfigureServices(settings);

        // If Spotify enabled but no refresh token, run interactive auth to get one
        if (settings.EnableSpotify && string.IsNullOrWhiteSpace(settings.SpotifyRefreshToken))
        {
            Console.WriteLine("[Stage] Spotify authorization");
            var auth = services.GetRequiredService<ISpotifyAuthService>();
            try
            {
                var refresh = await auth.AcquireRefreshTokenAsync();
                Console.WriteLine("Got refresh token. Add this to your appsettings and restart:");
                Console.WriteLine(refresh);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Spotify auth failed: {ex.Message}");
            }
        }

        await ProcessMusicFiles(services, settings);

        Console.WriteLine("Press any key to exit...");
        Console.ReadKey();
    }

    private static IServiceProvider ConfigureServices(AppSettings settings)
    {
        var services = new ServiceCollection();

        services.AddSingleton(settings);
        services.AddHttpClient();
        services.AddSingleton<ITrackMetadataService>(sp => new TrackMetadataService(settings.DefaultAlbum));
        services.AddSingleton<IItunesService, ItunesService>();
        services.AddSingleton<IArtworkService, ArtworkService>();
        services.AddSingleton<IReportService>(sp => new HtmlReportService(settings.HtmlReportPath));

        if (settings.EnableSpotify)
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
        }

        return services.BuildServiceProvider();
    }

    private static async Task ProcessMusicFiles(IServiceProvider services, AppSettings settings)
    {
        var metadataService = services.GetRequiredService<ITrackMetadataService>();
        var itunesService = services.GetRequiredService<IItunesService>();
        var artworkService = services.GetRequiredService<IArtworkService>();
        var reportService = services.GetRequiredService<IReportService>();

        if (!Directory.Exists(settings.MusicFolder))
        {
            Console.WriteLine($"Folder not found: {settings.MusicFolder}");
            return;
        }

        Console.WriteLine("[Stage 1/3] Scan files");
        var mp3Files = Directory.GetFiles(settings.MusicFolder, "*.mp3", SearchOption.AllDirectories);
        Console.WriteLine($"Found {mp3Files.Length} mp3 files.");

        Console.WriteLine("[Stage 2/3] Generate report and embed artwork where possible");
        await reportService.InitializeReportAsync();

        var filesWithoutArtwork = mp3Files.Where(filePath =>
        {
            try
            {
                var file = TagLib.File.Create(filePath);
                return !(file.Tag.Pictures is { Length: > 0 });
            }
            catch
            {
                return false;
            }
        }).ToList();

        Console.WriteLine($"Files without artwork: {filesWithoutArtwork.Count}");

        foreach (var filePath in filesWithoutArtwork)
        {
            Console.WriteLine($"Processing: {Path.GetFileName(filePath)}");

            try
            {
                var trackInfo = await metadataService.ExtractTrackInfoAsync(filePath);
                
                if (!trackInfo.HasValidMetadata)
                {
                    await reportService.AddErrorEntryAsync(filePath, "missing artist/title info");
                    Console.WriteLine("Missing artist/title info, skipping.");
                    continue;
                }

                await metadataService.UpdateTrackMetadataAsync(trackInfo);

                Console.WriteLine("Searching for cover...");
                var coverUrl = await itunesService.SearchForCoverArtAsync(trackInfo.Artist, trackInfo.Title);

                if (string.IsNullOrWhiteSpace(coverUrl))
                {
                    await reportService.AddMissingArtworkEntryAsync(trackInfo.Artist, trackInfo.Title);
                    Console.WriteLine("No cover found, added search link to report.");
                    continue;
                }

                Console.WriteLine("Downloading and embedding artwork...");
                await artworkService.DownloadAndEmbedArtworkAsync(coverUrl, filePath, settings.ArtworkSize, settings.JpegQuality);
                Console.WriteLine("Artwork embedded.");
                await Task.Delay(200);
            }
            catch (Exception ex)
            {
                await reportService.AddErrorEntryAsync(filePath, ex.Message);
                Console.WriteLine($"Error processing {Path.GetFileName(filePath)}: {ex.Message}");
            }
        }

        await reportService.FinalizeReportAsync();
        Console.WriteLine($"Report saved at: {settings.HtmlReportPath}");

        // Stage 3: Spotify sync from local library to playlist
        Console.WriteLine("[Stage 3/3] Spotify sync");
        if (settings.EnableSpotify && !string.IsNullOrWhiteSpace(settings.SpotifyRefreshToken))
        {
            var spotify = services.GetRequiredService<ISpotifyService>();

            Console.WriteLine("Fetching existing playlist tracks...");
            var existingUris = await spotify.GetPlaylistTrackUrisAsync();
            Console.WriteLine($"Playlist currently has {existingUris.Count} tracks.");

            Console.WriteLine("Collecting local tracks (artist/title)...");
            var localTracks = new List<(string artist, string title)>();
            var processed = 0;
            foreach (var f in mp3Files)
            {
                try
                {
                    var ti = await metadataService.ExtractTrackInfoAsync(f);
                    if (ti.HasValidMetadata)
                        localTracks.Add((ti.Artist, ti.Title));
                }
                catch { /* ignore bad files */ }

                processed++;
                if (processed % 200 == 0)
                    Console.WriteLine($"  scanned {processed}/{mp3Files.Length}...");
            }
            Console.WriteLine($"Local valid tracks: {localTracks.Count}");

            Console.WriteLine("Resolving Spotify URIs for local tracks (this may take a while)...");
            var toAddUris = new List<string>();
            var notFound = new List<(string artist, string title)>();
            var resolved = 0;
            foreach (var (artist, title) in localTracks)
            {
                var uri = await spotify.FindTrackUriAsync(artist, title);
                if (!string.IsNullOrEmpty(uri))
                {
                    if (!existingUris.Contains(uri))
                        toAddUris.Add(uri);
                }
                else
                {
                    notFound.Add((artist, title));
                    await reportService.AddSpotifyNotFoundEntryAsync(artist, title);
                }
                resolved++;
                if (resolved % 50 == 0)
                    Console.WriteLine($"  resolved {resolved}/{localTracks.Count} (candidates: {toAddUris.Count}, not found: {notFound.Count})");
            }

            // Deduplicate candidates vs themselves
            toAddUris = toAddUris.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            Console.WriteLine($"Candidates not in playlist: {toAddUris.Count}; Not found on Spotify: {notFound.Count}");

            // Update the report with the new Spotify-not-found section
            await reportService.FinalizeReportAsync();
            Console.WriteLine($"Updated report with Spotify not found list: {settings.HtmlReportPath}");

            if (toAddUris.Count == 0)
            {
                Console.WriteLine("Nothing to add. Playlist is in sync.");
                return;
            }

            Console.Write($"Add these {toAddUris.Count} tracks to playlist {settings.SpotifyPlaylistId}? [y/N]: ");
            var answer = Console.ReadLine();
            if (!string.Equals(answer, "y", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Spotify sync skipped by user.");
                return;
            }

            Console.WriteLine("Adding tracks in batches...");
            try
            {
                await spotify.AddUrisToPlaylistAsync(toAddUris, (done, total) =>
                {
                    Console.WriteLine($"  Added {done}/{total}...");
                });
                Console.WriteLine("Spotify playlist updated.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to add tracks to Spotify: {ex.Message}");
            }
        }
        else if (settings.EnableSpotify && string.IsNullOrWhiteSpace(settings.SpotifyRefreshToken))
        {
            Console.WriteLine("Spotify refresh token not set. Cannot sync.");
        }
        else
        {
            Console.WriteLine("Spotify disabled.");
        }
    }
}
