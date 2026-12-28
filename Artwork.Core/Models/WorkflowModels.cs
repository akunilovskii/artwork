using System.ComponentModel;

namespace Artwork.Core.Models;

public enum FileCheckStatus { Ready, MissingMetadata, Updated, MissingCover, Error }

public sealed record ScanResultItem(string FilePath, FileCheckStatus Status)
{
    public string Filename => Path.GetFileName(FilePath);
}

public sealed class YouTubeCandidateItem : INotifyPropertyChanged
{
    private bool _isSelected;
    private string _status = string.Empty;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }
    public string File { get; set; } = string.Empty;
    public string LocalArtist { get; set; } = string.Empty;
    public string LocalTitle { get; set; } = string.Empty;
    public string RemoteArtist { get; set; } = string.Empty;
    public double RemoteSeconds { get; set; }
    public string RemoteTitle { get; set; } = string.Empty;
    public string Status
    {
        get => _status;
        set
        {
            if (string.Equals(_status, value, StringComparison.Ordinal))
            {
                return;
            }

            _status = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
        }
    }
    public string RemoteUri { get; set; } = string.Empty;
    public bool NeedsReview { get; init; }
    public bool CanSelect => !string.IsNullOrWhiteSpace(RemoteUri);

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed record PlaylistOption(string Id, string Name)
{
    public override string ToString() => Name;
}

public sealed record YouTubeProgress(bool IsIndeterminate, int Percentage, string Message);
