using Artwork.Win.Services;

namespace Artwork.Win.ViewModels;

public sealed class LocalLibrary
{
    private readonly ISettingsStore _settings;
    private readonly FolderSongs _folderSongs = new();
    private string? _displayFolder;

    public SongCollection Songs { get; } = new("Выбери папку с музыкой.");

    public LocalLibrary(ISettingsStore settings)
    {
        _settings = settings;
        settings.SettingsChanged += (_, _) =>
        {
            if (_displayFolder != null && _displayFolder != settings.Current.MusicFolder)
                _ = RefreshAsync();
        };
    }

    public Task RefreshAsync()
    {
        var folder = _settings.Current.MusicFolder;
        bool sameFolder = _displayFolder == folder;
        _displayFolder = folder;
        return Songs.LoadAsync(string.IsNullOrWhiteSpace(folder) ? null :
            token => Task.Run(() => _folderSongs.ReadFolder(folder, token), token), sameFolder);
    }
}
