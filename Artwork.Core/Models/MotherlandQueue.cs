using System.Text.Json;
using System.Text.Json.Serialization;

namespace Artwork.Core.Models;

public record MotherlandTrack(string Id, string Title, string Artist, bool Available, int Seconds = 0)
{
    [JsonIgnore] public string Key => Id.Length > 0 ? Id : Fallback;
    [JsonIgnore] public string Fallback => Artist + "\n" + Title;
    [JsonIgnore] public string MatchKey => string.Concat(
        (Artist.Split([", ", " feat. "], StringSplitOptions.None)[0] + "|" + Title)
            .Where(c => c is not ('(' or ')' or ' '))).ToUpperInvariant();
    [JsonIgnore] public string Label => Artist + " / " + Title;
}

public record MotherlandBatch(List<MotherlandTrack> Tracks, bool OldestFirst, int Total = 0);

public sealed class MotherlandQueue
{
    public List<MotherlandTrack> Tracks { get; set; } = [];
    public Dictionary<string, string> Decisions { get; set; } = [];
    [JsonIgnore] public HashSet<string> UnmatchedKeys { get; } = [];
    [JsonIgnore] public Dictionary<string, string> LocalFiles { get; set; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Volume { get; set; }
    public int Total { get; set; }
    public string? Current { get; set; }

    public bool HasMatchingPrefix(MotherlandBatch batch) =>
        batch.Total == Tracks.Count && batch.Tracks.Count > 0 && batch.Tracks.Count < Tracks.Count &&
        batch.Tracks.Zip(Tracks).All(pair => pair.First.Key == pair.Second.Key &&
            pair.First.Available == pair.Second.Available && pair.First.Title == pair.Second.Title &&
            pair.First.Artist == pair.Second.Artist);

    public void Merge(IEnumerable<MotherlandTrack> incoming, bool oldestFirst = false)
    {
        var batch = incoming.DistinctBy(t => t.Key).ToList();
        var previous = Tracks.ToLookup(t => t.MatchKey);
        var distinct = batch.ToLookup(t => t.MatchKey);
        var replaced = new HashSet<string>();
        foreach (var track in batch)
        {
            if (distinct[track.MatchKey].Count() != 1) continue;
            foreach (var old in previous[track.MatchKey])
            {
                if (old.Key == track.Key) continue;
                // Regional editions may replace a community upload with a catalog recording.
                if (old.Available && track.Available &&
                    (old.Fallback != track.Fallback || old.Id.StartsWith("-34035188_") == track.Id.StartsWith("-34035188_"))) continue;
                if (Decisions.TryGetValue(old.Key, out var choice))
                {
                    if (Decisions.TryGetValue(track.Key, out var other) && other != choice) continue;
                    Decisions[track.Key] = choice;
                    Decisions.Remove(old.Key);
                }
                if (Current == old.Key) Current = track.Key;
                replaced.Add(old.Key);
            }
        }
        var retained = Tracks.Where(t => !replaced.Contains(t.Key)).ToList();
        if (oldestFirst)
        {
            var keys = batch.Select(t => t.Key).ToHashSet();
            Tracks = retained.Where(t => !keys.Contains(t.Key)).Concat(batch).ToList();
        }
        else Tracks = batch.Concat(retained).DistinctBy(t => t.Key).ToList();
    }

    public IEnumerable<MotherlandTrack> Filter(int mode) => Tracks.Where(t => mode switch
    {
        4 => true,
        1 => LocalFiles.ContainsKey(t.Key),
        2 => !t.Available || UnmatchedKeys.Contains(t.Key),
        3 => !LocalFiles.ContainsKey(t.Key) && Decisions.GetValueOrDefault(t.Key) == "skip",
        _ => t.Available && !LocalFiles.ContainsKey(t.Key) && Decisions.GetValueOrDefault(t.Key) != "skip"
    });

    public string? NextPlayableKey(string currentKey, IEnumerable<string> visibleKeys, bool newestFirst)
    {
        // An approval can remove the playing song from the filtered view before it ends.
        var visible = visibleKeys.ToHashSet();
        int index = Tracks.FindIndex(t => t.Key == currentKey);
        if (index < 0) return null;
        int step = newestFirst ? 1 : -1;
        for (int i = index + step; i >= 0 && i < Tracks.Count; i += step)
        {
            var track = Tracks[i];
            if (track.Available && visible.Contains(track.Key)) return track.Key;
        }
        return null;
    }

    public static MotherlandQueue Load(string path)
    {
        if (!File.Exists(path)) return new();
        var queue = JsonSerializer.Deserialize<MotherlandQueue>(File.ReadAllText(path)) ?? throw new InvalidDataException();
        foreach (var key in queue.Decisions.Where(x => x.Value == "favorite").Select(x => x.Key).ToArray())
            queue.Decisions.Remove(key);
        return queue;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
        File.Move(path + ".tmp", path, true);
    }
}
