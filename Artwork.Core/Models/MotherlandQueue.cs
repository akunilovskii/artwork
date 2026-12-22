using System.Text.Json;
using System.Text.Json.Serialization;

namespace Artwork.Core.Models;

public record MotherlandTrack(string Id, string Title, string Artist, bool Available)
{
    [JsonIgnore] public string Key => Id.Length > 0 ? Id : Fallback;
    [JsonIgnore] public string Fallback => Artist + "\n" + Title;
    [JsonIgnore] public string Label => Artist + " / " + Title;
}

public record MotherlandBatch(List<MotherlandTrack> Tracks, bool OldestFirst);

public sealed class MotherlandQueue
{
    public List<MotherlandTrack> Tracks { get; set; } = [];
    public Dictionary<string, string> Decisions { get; set; } = [];
    public string? Current { get; set; }

    public void Merge(IEnumerable<MotherlandTrack> incoming, bool oldestFirst = false)
    {
        var batch = incoming.DistinctBy(t => t.Key).ToList();
        var previous = Tracks.GroupBy(t => t.Fallback).ToDictionary(g => g.Key, g => g.ToList());
        var replaced = new HashSet<string>();
        foreach (var track in batch)
        {
            if (!previous.TryGetValue(track.Fallback, out var matches) || matches.Count != 1) continue;
            var old = matches[0];
            if (old.Key == track.Key || (old.Available && track.Available)) continue;
            if (Decisions.Remove(old.Key, out var choice)) Decisions.TryAdd(track.Key, choice);
            if (Current == old.Key) Current = track.Key;
            replaced.Add(old.Key);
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
        1 => Decisions.GetValueOrDefault(t.Key) == "favorite",
        2 => !t.Available,
        3 => Decisions.GetValueOrDefault(t.Key) == "skip",
        _ => t.Available && !Decisions.ContainsKey(t.Key)
    });

    public static MotherlandQueue Load(string path) => File.Exists(path)
        ? JsonSerializer.Deserialize<MotherlandQueue>(File.ReadAllText(path)) ?? throw new InvalidDataException()
        : new();

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
        File.Move(path + ".tmp", path, true);
    }
}
