using System.IO;
using Artwork.Core.Models;
using Artwork.Win.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Artwork.Win.ViewModels;

public partial class MotherlandViewModel : ObservableObject
{
    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork", "Motherland.json");
    private readonly IDialogService _dialogs;
    private MotherlandQueue? _queue;
    [ObservableProperty] private int mode = 4;
    [ObservableProperty] private bool newestFirst;
    [ObservableProperty] private MotherlandTrack? selected;
    [ObservableProperty] private List<MotherlandTrack> rows = [];
    [ObservableProperty] private string summary = "";
    [ObservableProperty] private string status = "Sign in to VK below, then import the loaded tracks.";
    public Func<string, Task>? Play { get; set; }

    public MotherlandViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
    }

    public void Open()
    {
        if (_queue != null) return;
        try
        {
            _queue = MotherlandQueue.Load(PathName);
            Refresh();
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Save()
    {
        try { _queue?.Save(PathName); }
        catch (Exception ex) { _dialogs.ShowMessage("Queue could not be saved", ex.Message); }
    }

    public void Import(MotherlandBatch source)
    {
        if (_queue == null) return;
        var batch = source.Tracks;
        if (batch.Count == 0)
        {
            Status = "No tracks detected. Open Motherland in VK, sign in and scroll to Tracks.";
            return;
        }
        var blocked = _queue.Tracks.Where(t => !t.Available).Select(t => t.Fallback).ToHashSet();
        var restored = batch.Count(t => t.Available && blocked.Contains(t.Fallback));
        _queue.Merge(batch, source.OldestFirst);
        Refresh();
        Save();
        Status = $"Read {batch.Count} from VK. Newly available: {restored}. Scroll down in VK and import again for more.";
    }

    partial void OnNewestFirstChanged(bool value) => Refresh();

    partial void OnModeChanged(int value) => Refresh();

    partial void OnSelectedChanged(MotherlandTrack? value)
    {
        if (_queue == null || Mode is not (0 or 4) || value == null || _queue.Current == value.Key) return;
        _queue.Current = value.Key;
        Save();
    }

    private void Refresh()
    {
        if (_queue == null) return;
        var key = Mode is 0 or 4 ? _queue.Current : Selected?.Key;
        var tracks = _queue.Filter(Mode);
        Rows = (NewestFirst ? tracks : tracks.Reverse()).ToList();
        Selected = Rows.FirstOrDefault(t => t.Key == key) ?? Rows.FirstOrDefault();
        Summary = $"{_queue.Filter(0).Count()} new    /    {_queue.Filter(1).Count()} favorites    /    " +
            $"{_queue.Filter(2).Count()} unavailable    /    {_queue.Tracks.Count} saved";
    }

    [RelayCommand]
    private async Task DecideAsync(string choice)
    {
        if (Selected == null || _queue == null) return;
        int index = Rows.IndexOf(Selected);
        if (choice == "reset") _queue.Decisions.Remove(Selected.Key);
        else _queue.Decisions[Selected.Key] = choice;
        var next = Mode is 0 or 4 && choice != "reset"
            ? Rows.Skip(index + 1).FirstOrDefault(t => t.Available) : null;
        if (next != null) _queue.Current = next.Key;
        Refresh();
        Save();
        if (next != null && Play != null) await Play(next.Id);
    }

    [RelayCommand]
    private async Task MoveAsync(string direction)
    {
        if (Selected == null || Play == null) return;
        var index = Rows.IndexOf(Selected);
        var candidates = direction == "back" ? Rows.Take(index).Reverse() : Rows.Skip(index + 1);
        var next = candidates.FirstOrDefault(track => track.Available);
        if (next == null) { Status = "No further playable tracks in this direction."; return; }
        Selected = next;
        await Play(next.Id);
    }
}
