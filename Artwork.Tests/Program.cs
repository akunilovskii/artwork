using Artwork.Core.Models;
using Artwork.Core.Services;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

static void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    Console.WriteLine($"PASS {description}");
}

{
    var target = new MotherlandTrack("ya:1", "Всё и сразу", "Привет, TERELYA", true, 159);
    var exact = new VkCandidate("все и сразу", "TERELYA , Привет", 159, "vk1");
    var queueTrack = target with { Id = exact.Id };
    Check(VkCatalogMatch.SameRecording(queueTrack, exact), "Route an exact VK search match to its existing playlist row");
    Check(!VkCatalogMatch.SameRecording(queueTrack, exact with { Id = "different" }) &&
        !VkCatalogMatch.SameRecording(queueTrack, exact with { Title = "Всё и сразу (Live)" }) &&
        !VkCatalogMatch.SameRecording(queueTrack with { Available = false }, exact) &&
        !VkCatalogMatch.SameRecording(queueTrack with { Id = "" }, exact with { Id = "" }),
        "Never route a different, unavailable or unidentified VK recording to the playlist");
    var close = exact with { Seconds = 158, Id = "vk2" };
    var farther = exact with { Seconds = 162, Id = "vk3" };
    Check(VkCatalogMatch.Select(target, [farther, close, exact]).Choice == exact,
        "Prefer the exact duration over higher VK search ranks");
    Check(VkCatalogMatch.Select(target, [farther, close]).Choice == close,
        "Choose the nearest eligible duration");
    Check(VkCatalogMatch.Select(target, [farther]).Choice == farther,
        "Allow a three-second duration difference");
    Check(VkCatalogMatch.Select(target, [exact with { Seconds = 163 }, exact with { Seconds = 0 }]).Choice == null,
        "Require reliable duration within tolerance");
    Check(VkCatalogMatch.Select(target, [close, exact with { Seconds = 160 }]).Matches == 2,
        "Ask for a choice on equal duration differences");
    Check(VkCatalogMatch.Select(target, [exact, exact]).Choice == exact,
        "Collapse repeated VK rows for one recording");
    Check(VkCatalogMatch.Select(target, [exact, exact with { Id = "another" }]).Choice == null,
        "Keep distinct VK IDs ambiguous even with an exact duration");
    Check(VkCatalogMatch.Select(target, [exact with { Title = "Всё и сразу (Live)" },
        exact with { Title = "Всё и сразу remix" }, exact with { Artist = "Другой" }, close]).Choice == close,
        "Exclude wrong credits and versions before ranking durations");
}

using (var catalog = new MotherlandCatalog(":memory:"))
{
    const string playlistSample = """
        {"result":{"trackCount":3,"tracks":[
        {"timestamp":"2026-01-01T00:00:00Z","track":{"id":1,"title":"First","artists":[{"name":"A & B"}],"durationMs":90000}},
        {"timestamp":"2026-03-01T00:00:00Z","track":{"id":"2","title":"Second","albums":[{"title":"A & B"}],"artists":[{"name":"C"}],"durationMs":120000}},
        {"timestamp":"2026-02-01T00:00:00Z","track":{"id":"1","title":"First","artists":[{"name":"A & B"}],"durationMs":90000}}]}}
        """;
    var entries = MotherlandCatalog.Parse(playlistSample);
    Check(entries.Count == 2 && entries[0].Track.Id == "ya:2" && entries[1].Added.Month == 2,
        "Sort by addition date and retain the latest occurrence of each ID");
    Check(entries[1].SearchUri == "https://vk.ru/audio?q=A%20%26%20B%20First", "Encode VK search as a single query");
    Check(entries[0].AlbumSearchUri == "https://vk.ru/audio?q=C%20A%20%26%20B" && entries[1].AlbumSearchUri == null,
        "Build an album fallback only for tracks with an album title");
    var prior = new MotherlandQueue { Tracks = [new("vk1", "First", "A & B", true, 91)], Decisions = { ["vk1"] = "skip" } };
    catalog.Update(entries, prior);
    Check(catalog.Read().First().Song.Album == "A & B", "Preserve album metadata in the offline catalog");
    Check(catalog.Read().Single(x => x.Rejected).Song.Track.Id == "ya:1", "Import a matching rejection by credits and duration");
    prior.Tracks.Add(new("vk2", "Second", "C", true, 120));
    prior.Decisions["vk2"] = "skip";
    catalog.ImportLegacyRejections(prior);
    Check(catalog.Read().All(x => x.Rejected), "Merge later VK skips into existing catalog rows once");
    catalog.Reject("ya:2", false);
    catalog.ImportLegacyRejections(prior);
    Check(!catalog.Read().Single(x => x.Song.Track.Id == "ya:2").Rejected, "Keep a cleared catalog rating after reopening");
    catalog.Reject("ya:1", false);
    catalog.Update([entries[0]], prior);
    Check(catalog.Read().Count(x => !x.Active) == 1, "Keep removed tracks in history");
    catalog.Update(entries, prior);
    Check(catalog.Read().All(x => x.Active && !x.Rejected), "Do not restore a cleared rejection on refresh");
    bool partial = false;
    try { MotherlandCatalog.Parse(playlistSample.Replace("Count\":3", "Count\":4")); }
    catch (InvalidDataException) { partial = true; }
    Check(partial, "Reject an incomplete playlist before updating the cache");
}

using (var busyPort = new TcpListener(IPAddress.Loopback, 0))
{
    busyPort.Start();
    var preferred = $"http://{busyPort.LocalEndpoint}/";
    using var listener = YouTubeAuthService.StartCallbackListener(preferred);
    var actual = listener.Prefixes.Single();
    Check(actual != preferred && new Uri(actual).IsLoopback, "Use a free loopback port when the OAuth port is occupied");
    using var client = new HttpClient(new HttpClientHandler { UseProxy = false });
    var response = client.GetAsync(actual + "?code=test");
    var context = await listener.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5));
    var code = context.Request.QueryString["code"];
    context.Response.Close();
    using var result = await response;
    Check(result.IsSuccessStatusCode && code == "test", "Receive the OAuth redirect on the selected port");
}

foreach (int count in new[] { 1, 7, 8, 11, 17 })
{
    for (int page = 1; page <= count; page++)
    {
        var keys = PlaylistPage.Navigation(page, count).ToArray();
        var numbers = keys.Where(key => !key.Gap).Select(key => key.Number).ToArray();
        if (keys.Length != Math.Min(7, count) || keys.Single(key => key.Current).Number != page ||
            numbers[0] != 1 || numbers[^1] != count || !numbers.SequenceEqual(numbers.Distinct().Order()))
            throw new InvalidOperationException($"Invalid navigation for {page}/{count}");
    }
}
Check(PlaylistPage.Navigation(9, 17).Select(key => key.Number).SequenceEqual([1, 0, 8, 9, 10, 0, 17]), "Keep first, last and current pages in the navigation");

var queue = new MotherlandQueue();
var first = new MotherlandTrack("1", "Один", "Artist", true);
var second = new MotherlandTrack("2", "Два", "Artist", true);
var blocked = new MotherlandTrack("", "Три", "Group", false);
queue.Merge([first, second, blocked, first]);
Check(queue.Filter(0).SequenceEqual([first, second]), "Preserve order and remove duplicates");
Check(queue.Filter(2).Single() == blocked, "Keep unavailable tracks");
queue.UnmatchedKeys.Add(first.Key);
Check(queue.Filter(0).SequenceEqual([first, second]) && queue.Filter(2).Contains(first) && first.Available,
    "Keep an unmatched VK song in place and retryable in both filters");
queue.UnmatchedKeys.Remove(first.Key);
Check(queue.Filter(2).Single() == blocked && queue.Filter(0).First() == first,
    "A successful retry clears only the search failure");
Check(queue.HasMatchingPrefix(new([first, second], false, 3)), "Reuse a complete VK snapshot for an unchanged prefix");
Check(!queue.HasMatchingPrefix(new([second, first], false, 3)), "Refresh reordered playlists");
Check(!queue.HasMatchingPrefix(new([first], false, 4)), "Refresh playlist after a count change");
Check(!queue.HasMatchingPrefix(new([first with { Available = false }], false, 3)), "Refresh changed availability");
Check(!queue.HasMatchingPrefix(new([first with { Title = "Edited" }], false, 3)), "Refresh changed metadata");
Check(!queue.HasMatchingPrefix(new([], false, 3)), "Reject empty VK results");
var playback = new MotherlandQueue
{
    Tracks = [new("a", "шестеренки", "ясно.", true), new("b", "МАМА", "УЙМА", true),
        blocked, new("c", "цапля", "марево", true)],
    Decisions = { ["b"] = "skip" }
};
string? NextUnrated(string key, bool forward = true) =>
    playback.NextPlayableKey(key, playback.Filter(0).Select(t => t.Key), forward);
Check(NextUnrated("a") == "c", "Skip rejected and unavailable VK tracks on natural completion");
Check(NextUnrated("c", false) == "a", "Respect reverse order during autoplay");
Check(NextUnrated("c") == null, "Stop at the end of the filtered queue");
playback.LocalFiles["a"] = "saved.mp3";
Check(NextUnrated("a") == "c", "Advance from an approved track that left the filtered queue");
Check(playback.NextPlayableKey("a", ["b", "c"], true) == "b", "Keep rejected tracks playable in the full playlist");
var preferences = JsonSerializer.Deserialize<Artwork.Core.Configuration.AppSettings>("{}")!;
Check(preferences.FilterMode == 4, "Open legacy settings with all tracks");
var legacyConnection = JsonSerializer.Deserialize<Artwork.Core.Configuration.AppSettings>("""{"YouTubeEnabled":false}""")!;
Check(!legacyConnection.HasYouTubeCredentials, "Allow local use without Google credentials");
legacyConnection.YouTubeClientId = "client";
legacyConnection.YouTubeClientSecret = "secret";
legacyConnection.YouTubeRefreshToken = "token";
Check(legacyConnection.HasYouTubeCredentials && !JsonSerializer.Serialize(legacyConnection).Contains("YouTubeEnabled"),
    "Ignore the legacy switch when Google credentials are present");
preferences.FilterMode = 0;
preferences.Playback = new("01 - Artist - Song.mp3", null, "Artist", "Song", 36.75, 212);
preferences.VerifiedMatches["song.mp3"] = new("Artist", "Song", "abcdefghijk", 212);
var restoredPreferences = JsonSerializer.Deserialize<Artwork.Core.Configuration.AppSettings>(JsonSerializer.Serialize(preferences))!;
var verifiedPair = restoredPreferences.VerifiedMatches["song.mp3"];
Check(verifiedPair == preferences.VerifiedMatches["song.mp3"] &&
    verifiedPair != (verifiedPair with { VideoId = "other-video" }) &&
    verifiedPair != (verifiedPair with { Seconds = 201 }) &&
    verifiedPair != (verifiedPair with { Title = "Other" }), "Restore verification only for the same local track and YouTube video");
Check(restoredPreferences.FilterMode == 0 && restoredPreferences.Playback == preferences.Playback,
    "Restore the unrated filter and a fractional local playback position");
queue.Current = second.Key;
queue.LocalFiles[first.Key] = "local.mp3";
queue.Decisions[blocked.Key] = "skip";
queue = JsonSerializer.Deserialize<MotherlandQueue>(JsonSerializer.Serialize(queue))!;
Check(!queue.Filter(1).Any(), "Never persist a disk-derived favorite");
queue.LocalFiles[first.Key] = "local.mp3";
var enabled = blocked with { Available = true, Id = "3" };
queue.Merge([enabled, second]);
Check(queue.Current == second.Key && queue.Filter(0).Single() == second, "Resume after reimport");
Check(queue.Filter(1).Single() == first, "Keep favorites outside the loaded window");
Check(queue.Filter(3).Single() == enabled && !queue.Filter(2).Any(), "Carry choices across availability changes");
queue.Merge([second, first, enabled]);
Check(queue.Tracks.Count == 3 && queue.Filter(0).Single() == second, "Repeated imports are idempotent");

var older = new MotherlandTrack("4", "Older", "Artist", true);
queue.Merge([first, older], oldestFirst: true);
Check(queue.Filter(4).Reverse().First() == older && queue.Filter(4).Count() == 4, "Append archive in chronological order");
const string sample = "vless://00000000-0000-4000-8000-000000000000@127.0.0.1:1?security=none&type=tcp#Test";
var encoded = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(sample));
var server = Artwork.Core.Services.PlayerSubscription.Parse(encoded).Single();
Check(server.Name == "Test" && server.ToString() == "Test", "Parse a base64 subscription without displaying credentials");
Check((await Artwork.Core.Services.PlayerSubscription.LoadAsync(sample)).Count == 1, "Accept an individual VLESS server");
var legacy = Artwork.Core.Services.PlayerServer.RestoreProfile(server.ExportConfiguration());
Check(legacy.Source == null && legacy.Name == "127.0.0.1" && legacy.MaskedAddress == "vless://••••@127.0.0.1:1", "Show a masked endpoint for a legacy profile");
const string subscription = "https://example.org/private?token=hidden";
var chosen = Artwork.Core.Services.PlayerSubscription.Parse(encoded, subscription).Single();
var restored = Artwork.Core.Services.PlayerServer.RestoreProfile(chosen.SaveProfile());
Check(restored.Name == "Test" && restored.Source == subscription && restored.MaskedAddress == "https://example.org/••••" &&
    restored.ExportConfiguration() == server.ExportConfiguration(), "Restore server and subscription without displaying the token");
var config = Artwork.Core.Services.PlayerProxy.Configuration("""{"inbounds":[{"listen":"0.0.0.0"}],"outbounds":[{"protocol":"freedom"},{"protocol":"socks","settings":{}}]}""", 19001);
Check(!config.Contains("0.0.0.0") && !config.Contains("freedom") && config.Contains("127.0.0.1"), "Restrict proxy to loopback and omit unrelated outbound rules");
if (args.Contains("--xray"))
{
    using var local = await server.ConnectAsync();
    Check(local.Port > 0, "Start the bundled Xray listener without contacting a remote server");
}

var regional = new MotherlandQueue();
var collaboration = new MotherlandTrack("", "Song (demo)", "Artist, Guest", false);
regional.Merge([collaboration]);
regional.Decisions[collaboration.Key] = "skip";
regional.Current = collaboration.Key;
var published = new MotherlandTrack("-200_7", "Song demo", "Artist", true);
regional.Merge([published]);
Check(regional.Filter(3).Single() == published && regional.Current == published.Key, "Preserve selection across regional credits");
var duplicate = new MotherlandTrack("-200_8", "Song demo", "Artist", true);
regional.Merge([published, duplicate]);
Check(regional.Tracks.Count == 2, "Preserve distinct versions in the same playlist");
var header = new byte[64];
"mp4a"u8.CopyTo(header);
"sidx"u8.CopyTo(header.AsSpan(12));
header[27] = 1;
header[39] = 1;
header[47] = 149;
Check(Artwork.Core.Services.AudioExport.Duration(header) == 149, "Read DASH index duration");
"enca"u8.CopyTo(header.AsSpan(4));
Check(Artwork.Core.Services.AudioExport.Duration(header) == 0, "Reject a protected audio entry");
Check(Artwork.Core.Services.AudioExport.Duration(header.AsSpan(0, 24)) == 0, "Reject incomplete indexes");

var originalTag = new TagLib.Id3v2.Tag { Version = 3, Title = "Песня", Performers = ["Артист"], Track = 32 };
byte[] audioFrames = [0xff, 0xfb, 0x90, 0x64, 1, 2, 3, 4];
var mp3 = originalTag.Render().Data.Concat(audioFrames).ToArray();
var art = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
{
    var options = new Artwork.Core.Configuration.AppSettings { MusicFolder = @"C:\Music\Indie", FilenamePattern = "%title% - %artist%" };
    var metadata = new TrackMetadataService(options);
    var tag = new TagLib.Id3v2.Tag { Track = 17, Performers = ["A", "B"] };
    var plan = metadata.Inspect(tag, "Track - Artist.mp3")!;
    Check(plan.CanProcess && plan.Title == "Track" && plan.Artist == "A" && plan.Album == "Indie",
        "Use the configured filename pattern only for missing tags");
    Check(tag.Title == null && tag.Album == null, "Checking a track never edits its tags");
    Check(!metadata.Inspect(new TagLib.Id3v2.Tag(), "unknown.mp3")!.CanProcess, "Skip unresolved filenames");

    using var client = new HttpClient(new ArtworkTestHandler(art));
    var jpeg = await new ArtworkService(client).DownloadJpegAsync("https://example.invalid/cover", 128, 70, default);
    using var stream = new MemoryStream(jpeg!);
    using var bitmap = new System.Drawing.Bitmap(stream);
    Check(bitmap.Width == 128 && bitmap.Height == 128 && bitmap.RawFormat.Guid == System.Drawing.Imaging.ImageFormat.Jpeg.Guid,
        "Produce a square JPEG with the configured size");
    TrackMetadataService.Apply(tag, plan, jpeg);
    Check(tag.Performers.SequenceEqual(["A", "B"]) && tag.Track == 17 && tag.Title == "Track" && tag.Album == "Indie",
        "Preserve multi-artist credits and numbering during MP3 repair");
    Check(metadata.Inspect(tag, "Track - Artist.mp3") == null, "Skip a complete track on the next check");
    options.KeepExistingAlbum = true;
    options.AlbumArtistVariousArtists = true;
    tag.Album = null;
    Check(metadata.Inspect(tag, "Track - Artist.mp3") == null, "Respect intentionally empty albums");
    tag.AlbumArtists = [];
    var remaining = metadata.Inspect(tag, "Track - Artist.mp3")!;
    TrackMetadataService.Apply(tag, remaining, art);
    Check(string.IsNullOrEmpty(tag.Album) && tag.FirstAlbumArtist == "Various Artists" &&
        tag.Pictures.Single().Data.Data.SequenceEqual(jpeg!), "Preserve existing artwork while filling missing album artist");
}

var tagged = AudioExport.EmbedCover(mp3, art);
var readTag = new TagLib.Id3v2.Tag(new TagLib.ByteVector(tagged));
Check(readTag.Pictures.Single() is { Type: TagLib.PictureType.FrontCover, MimeType: "image/png" } image &&
    image.Data.Data.SequenceEqual(art), "Embed the track image as ID3 front cover");
Check(readTag.Title == originalTag.Title && readTag.Track == 32 && readTag.FirstPerformer == "Артист" &&
    tagged.AsSpan((int)new TagLib.Id3v2.Header(new TagLib.ByteVector(tagged, 10)).CompleteTagSize).SequenceEqual(audioFrames),
    "Preserve MP3 frames and numbered metadata when adding artwork");

var song = new MotherlandTrack("test", "Всё остановится", "Lurmish", true, 190);
Check(LocalMusicIndex.Matches(song, "03 - Lurmish - Все остановится.mp3", "", "", 190), "Recognize numbered Russian Indie filenames");
Check(LocalMusicIndex.Matches(song, "03 - Всё остановится.mp3", "LURMISH", "Всё остановится", 192), "Verify album tracks by artist and title tags");
Check(!LocalMusicIndex.Matches(song, "03 - Всё остановится.mp3", "Other", "Всё остановится", 190), "Reject a different artist");
Check(!LocalMusicIndex.Matches(song, "03 - Всё остановится.mp3", "Lurmish", "Всё остановится (live)", 190), "Keep live versions distinct");
Check(!LocalMusicIndex.Matches(song, "03 - Всё остановится.mp3", "Lurmish", "Всё остановится", 200), "Reject conflicting durations");
var duet = new MotherlandTrack("ya:1", "ЖЗЛ", "Холодный ты, Конец туристического сезона", true, 246);
Check(VkCatalogMatch.SameCredits("Холодный ты feat. Конец туристического сезона", duet.Artist),
    "Treat VK feat. and catalog commas as equivalent credits for ЖЗЛ");
Check(VkCatalogMatch.SameCredits("КОНЕЦ ТУРИСТИЧЕСКОГО СЕЗОНА ft. Холодный ты", duet.Artist),
    "Allow credit order and case differences");
Check(VkCatalogMatch.SameCredits("Холодный ты featuring Конец туристического сезона", duet.Artist),
    "Recognize the long featuring separator");
Check(!VkCatalogMatch.SameCredits("Холодный ты", duet.Artist) &&
    !VkCatalogMatch.SameCredits("Холодный ты, Другой", duet.Artist) &&
    !VkCatalogMatch.SameCredits(duet.Artist + ", Другой", duet.Artist),
    "Reject missing, substituted and additional performers");
Check(!VkCatalogMatch.SameCredits(null, duet.Artist) && !VkCatalogMatch.SameCredits("", "") &&
    !VkCatalogMatch.SameCredits("...", ",;"), "Reject absent or empty credits");
const string duetPath = "01 - Холодный ты feat. Конец туристического сезона - ЖЗЛ.mp3";
Check(LocalMusicIndex.Matches(duet, duetPath, "Холодный ты feat. Конец туристического сезона", "ЖЗЛ", 246),
    "Recognize featured credits in local tags");
Check(LocalMusicIndex.Matches(duet, duetPath, "", "", 246), "Recognize featured credits in numbered filenames");
Check(!LocalMusicIndex.Matches(duet, duetPath, "Холодный ты", "ЖЗЛ", 246), "Require all credited artists");
Check(!LocalMusicIndex.Matches(duet, duetPath, "Холодный ты ft. Конец туристического сезона", "ЖЗЛ (Live)", 246),
    "Keep alternate local versions distinct with featured credits");
if (args.Contains("--music"))
{
    var settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork", "settings.json");
    if (!File.Exists(settingsPath)) settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Artwork", "settings.json");
    using var settings = JsonDocument.Parse(File.ReadAllText(settingsPath));
    var folder = settings.RootElement.GetProperty("MusicFolder").GetString()!;
    var library = LocalMusicIndex.Scan(folder);
    var destination = AudioExport.Destination(folder, song with { Artist = "Test", Title = "Example" });
    Check(Path.GetDirectoryName(destination.Path) == folder, "Use the folder from settings");
    Console.WriteLine($"Preview: {destination.Path}");
    var sampleFile = Directory.EnumerateFiles(folder, "*.mp3").FirstOrDefault();
    if (sampleFile != null)
    {
        using var tags = TagLib.File.Create(sampleFile);
        var artist = string.Join(", ", tags.Tag.Performers);
        if (artist.Length > 0 && tags.Tag.Title is { Length: > 0 } title && artist != "Various Artists")
            Check(library.Find(new MotherlandTrack("local", title, artist, true)) != null, "Match a tagged file in the configured folder");
    }
}

var entry = new YouTubePlaylistEntry("entry-1", "video-1", "Всё остановится", "Lurmish - Topic");
var playlist = new PlaylistIndex([entry, new("entry-2", "video-2", "Арт – Море", "Label"), entry]);
Check(new PlaylistIndex([entry, entry with { ItemId = "repeated" }]).ByVideo("video-1") == entry &&
    playlist.ByVideo(null) == null && playlist.ByVideo("VIDEO-1") == null,
    "Index video IDs case-sensitively and preserve the first occurrence");
Check(playlist.Contains("LURMISH", "Все остановится") && playlist.Contains("арт", "Море"),
    "Recognize topic channels and artist-prefixed playlist titles");
Check(!playlist.Contains("Другой", "Море") && !playlist.Contains("Арт", "Море (live)")
    && !playlist.Contains("", "Море") && !new PlaylistIndex([]).Contains("Арт", "Море"),
    "Keep different artists, versions and empty playlists distinct");
Check(entry.Matches("Lurmish", "Все остановится") && !entry.Matches("Lurmish", "Всё")
    && !entry.Matches("Other", "Всё остановится"), "Only match exact artist and song for removal");
Check(!YouTubeMatcher.IsPossibleMatch("Lurmish – Всё остановится | РЕАКЦИЯ и РАЗБОР", "MAGGFA", "Lurmish", "Всё остановится"),
    "Exclude reaction videos from suggestions");
Check(YouTubeMatcher.IsPossibleMatch("Всё остановится", "Карина Люрмиш - Topic", "Lurmish", "Всё остановится"),
    "Suggest a translated artist alias for review");
Check(YouTubeMatcher.IsPossibleMatch("Механическое сердце", "Резина - Topic", "Резина, Евгения Корсетова", "Механическое сердце"),
    "Recognize the primary performer of a collaboration");
var tracks = new[] { "31", "32", "01", "02", "03", "34" }.Select(id => new YouTubePlaylistEntry(id, id, id, "Test")).ToList();
var order = new[] { "01", "02", "03", "31", "32", "34" };
var moves = YouTubeService.PlanOrder(tracks, order);
foreach (var move in moves)
{
    tracks.Remove(move.Track);
    tracks.Insert(move.Position, move.Track);
}
Check(tracks.Select(t => t.VideoId).SequenceEqual(order) && moves.Count == 2 &&
    YouTubeService.PlanOrder(tracks, order).Count == 0, "Restore library order without re-adding playlist entries");
using var fake = new PlaylistTestHandler();
using var testClient = new HttpClient(fake);
var testService = new YouTubeService(testClient, new Artwork.Core.Configuration.AppSettings { YouTubePlaylistId = "test-list" });
await testService.RemoveEntryAsync(entry, CancellationToken.None);
Check(fake.Deletes == 1, "Delete only the verified playlist entry, not the video");
try { await testService.RemoveEntryAsync(entry with { VideoId = "different" }, CancellationToken.None); }
catch (InvalidOperationException) { }
Check(fake.Deletes == 1, "Refuse a changed playlist entry before deletion");

await testService.ReplaceVersionAsync(entry, "other", CancellationToken.None);
Check(fake.Deletes == 2 && fake.Inserts == 1, "Replace at the original position after verified insertion");
try { await testService.ReplaceVersionAsync(entry, "video-1", CancellationToken.None); }
catch (InvalidOperationException) { }
Check(fake.Deletes == 2 && fake.Inserts == 1, "Reject a version already in the playlist");
fake.WrongPosition = true;
try { await testService.ReplaceVersionAsync(entry, "other", CancellationToken.None); }
catch (InvalidOperationException) { }
Check(fake.Deletes == 2 && fake.Inserts == 2, "Keep original on unexpected insert position");

using var searchHandler = new SearchTestHandler();
using var searchClient = new HttpClient(searchHandler);
var covers = new Artwork.Core.Services.ArtworkLookupService(searchClient);
Check(await covers.SearchForCoverArtAsync("Artist", "Title", 180, CancellationToken.None) ==
    "https://is1.mzstatic.com/600x600bb.jpg", "Choose exact panel artwork over a live version");
Check(await covers.SearchForCoverArtAsync("Artist", "Title", 190, CancellationToken.None) == null,
    "Reject artwork when duration differs");
Check(await covers.SearchForCoverArtAsync("Art", "Title", 180, CancellationToken.None) == null,
    "Reject partial artist match for panel artwork");
var search = new YouTubeService(searchClient, new());
var lengths = await search.GetDurationsAsync(Enumerable.Range(0, 50).Select(i => $"id{i}").Append("single").Append("single"), CancellationToken.None);
Check(searchHandler.BatchSizes.SequenceEqual([50, 1]) && lengths["single"].TotalSeconds == 219,
    "Deduplicate YouTube duration requests and batch up to 50 IDs");
Check(await search.FindTrackAsync("xypervoid", "starmilk", 289) is { NeedsReview: true, VideoId: "release" },
    "Read the artist from the release credit and require review");
Check(await search.FindTrackAsync("xvostik", "метро", 219.48) is { NeedsReview: false, VideoId: "single", Seconds: 219 },
    "Prefer the exact title, artist and duration over another version");
Check(await search.FindTrackAsync("kё", "Где ты", 275.2) is { NeedsReview: false, VideoId: "album" },
    "Match punctuation differences on an artist channel");
Check(await search.FindTrackAsync("Интурист", "Нефть", 419.71) is { NeedsReview: true, VideoId: "oil" },
    "Only suggest a translated title with matching artist and duration");
var versions = await search.SearchVersionsAsync("метро", "wrong", CancellationToken.None);
Check(versions.Count == 4 && versions.All(v => v.Id != "wrong") &&
    versions.Single(v => v.Id == "single").Duration.TotalSeconds == 219, "Exclude the rejected video and show alternative durations");
using var credits = JsonDocument.Parse("""{"description":"unrelated · xypervoid"}""");
Check(!YouTubeMatcher.HasReleaseCredit(credits.RootElement, "xypervoid", "starmilk"), "Reject credits for other titles");

sealed class ArtworkTestHandler(byte[] image) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(image) });
}

sealed class SearchTestHandler : HttpMessageHandler
{
    public List<int> BatchSizes { get; } = [];
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri!.AbsolutePath == "/youtube/v3/videos")
            BatchSizes.Add(request.RequestUri.Query.Split("&id=").Last().Split(',').Length);
        var body = request.RequestUri!.AbsolutePath switch
        {
            "/search" => """
                {"results":[
                  {"artistName":"Artist","trackName":"Title Live","trackTimeMillis":180000,"artworkUrl100":"wrong"},
                  {"artistName":"Artist","trackName":"Title","trackTimeMillis":180500,"artworkUrl100":"https://is1.mzstatic.com/100x100bb.jpg"}
                ]}
                """,
            "/token" => """{"access_token":"test"}""",
            "/youtube/v3/search" => """
                {"items":[
                  {"id":{"videoId":"release"},"snippet":{"title":"starmilk","channelTitle":"Release - Topic"}},
                  {"id":{"videoId":"wrong"},"snippet":{"title":"метро","channelTitle":"xvostik - Topic"}},
                  {"id":{"videoId":"single"},"snippet":{"title":"метро","channelTitle":"xvostik - Topic"}},
                  {"id":{"videoId":"album"},"snippet":{"title":"Где ты?","channelTitle":"kё - Topic"}},
                  {"id":{"videoId":"oil"},"snippet":{"title":"Oil","channelTitle":"Inturist - Topic"}}
                ]}
                """,
            "/youtube/v3/videos" => """
                {"items":[
                  {"id":"release","contentDetails":{"duration":"PT4M49S"},"snippet":{"description":"starmilk · xypervoid"}},
                  {"id":"wrong","contentDetails":{"duration":"PT6M"}},
                  {"id":"single","contentDetails":{"duration":"PT3M39S"}},
                  {"id":"album","contentDetails":{"duration":"PT4M35S"}},
                  {"id":"oil","contentDetails":{"duration":"PT7M"}}
                ]}
                """,
            _ => throw new InvalidOperationException("Unexpected request")
        };
        return Task.FromResult(new HttpResponseMessage { Content = new StringContent(body) });
    }
}

sealed class PlaylistTestHandler : HttpMessageHandler
{
    public int Deletes { get; private set; }
    public int Inserts { get; private set; }
    public bool WrongPosition { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri!.Host == "oauth2.googleapis.com")
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent("""{"access_token":"test","expires_in":3600}""") });
        if (request.Method == HttpMethod.Post)
        {
            using var payload = JsonDocument.Parse(request.Content!.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult());
            var snippet = payload.RootElement.GetProperty("snippet");
            if (snippet.GetProperty("position").GetInt32() != 0 || snippet.GetProperty("resourceId").GetProperty("videoId").GetString() != "other")
                throw new InvalidOperationException("Unexpected insert");
            Inserts++;
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(JsonSerializer.Serialize(new
            {
                snippet = new { playlistId = "test-list", position = WrongPosition ? 1 : 0, resourceId = new { videoId = "other" } }
            })) });
        }
        if (request.RequestUri.Query.Contains("playlistId=test-list"))
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(
                """{"items":[{"id":"entry-1","snippet":{},"contentDetails":{"videoId":"video-1"}}]}""") });
        if (request.RequestUri.AbsolutePath != "/youtube/v3/playlistItems" || !request.RequestUri.Query.StartsWith("?id=entry-1"))
            throw new InvalidOperationException("Unexpected request");
        if (request.Method == HttpMethod.Delete)
        {
            Deletes++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }
        return Task.FromResult(new HttpResponseMessage { Content = new StringContent(
            """{"items":[{"snippet":{"playlistId":"test-list","resourceId":{"videoId":"video-1"}}}]}""") });
    }
}
