using Artwork.Win.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Artwork.Win.ViewModels;

public partial class ScanViewModel : ObservableObject
{
    private readonly ISettingsStore _settings;
    [ObservableProperty] private string musicFolder = "";

    public ScanViewModel(ISettingsStore settings)
    {
        _settings = settings;
        settings.SettingsChanged += (_, _) =>
        {
            if (_initialized && MusicFolder != settings.Current.MusicFolder) Initialize();
        };
    }

    private readonly FolderSongs _folderSongs = new();
    private string? _displayFolder;
    public SongCollection Songs { get; } = new("Выбери папку с музыкой.");

    [RelayCommand]
    private Task RefreshSongsAsync()
    {
        var folder = MusicFolder;
        bool sameFolder = _displayFolder == folder;
        _displayFolder = folder;
        return Songs.LoadAsync(string.IsNullOrWhiteSpace(folder) ? null :
            token => Task.Run(() => _folderSongs.ReadFolder(folder, token), token), sameFolder);
    }

    private bool _initialized;

    public void Initialize()
    {
        _initialized = true;
        MusicFolder = _settings.Current.MusicFolder;
        _ = RefreshSongsAsync();
    }
}
