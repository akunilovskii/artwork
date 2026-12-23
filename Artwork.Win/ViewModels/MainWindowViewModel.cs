using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Artwork.Win.Services;

namespace Artwork.Win.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly MotherlandViewModel _motherland;
    private readonly ScanViewModel _scan;
    private readonly YouTubeViewModel _youTube;
    private readonly SettingsViewModel _settings;
    private CancellationTokenSource? _notificationCancellation;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageName), nameof(Section))]
    private object currentPage;
    public string PageName => CurrentPage.GetType().Name;
    public MotherlandViewModel Motherland => _motherland;
    public YouTubeViewModel YouTube => _youTube;
    internal ScanViewModel Library => _scan;

    internal async Task RefreshAfterRemovalAsync(bool local, bool remote)
    {
        if (local)
        {
            _youTube.ClearCandidates();
            await Task.WhenAll(_motherland.MatchFilesAsync(true), _scan.RefreshSongsCommand.ExecuteAsync(null));
        }
        if (remote) await _youTube.LoadSongsAsync();
    }

    public object? Section => CurrentPage == _motherland ? null : CurrentPage;

    partial void OnCurrentPageChanged(object value)
    {
        if (value != _motherland) _motherland.OpenConnection = false;
    }

    [ObservableProperty]
    private string notificationMessage = string.Empty;
    [ObservableProperty] private bool notificationBusy;
    [ObservableProperty] private bool notificationInfo;
    [ObservableProperty] private bool notificationWarning;
    [ObservableProperty] private bool notificationError;

    [ObservableProperty]
    private bool isNotificationVisible;

    public MainWindowViewModel(
        ScanViewModel scan,
        YouTubeViewModel youTube,
        SettingsViewModel settings,
        IDialogService dialogs,
        ISettingsStore store)
    {
        _motherland = new MotherlandViewModel(dialogs, store);
        _motherland.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(MotherlandViewModel.Status) || NotificationBusy) return;
            var status = _motherland.Status;
            if (!string.IsNullOrWhiteSpace(status)) ShowNotification(status, info: true);
            else if (NotificationInfo) IsNotificationVisible = false;
        };
        _scan = scan;
        _youTube = youTube;
        _settings = settings;
        currentPage = youTube;
        dialogs.NotificationRequested += OnNotificationRequested;
    }

    [RelayCommand]
    private void ShowMotherland()
    {
        _motherland.OpenConnection = false;
        CurrentPage = _motherland;
    }

    [RelayCommand]
    private async Task ShowLibraryAsync()
    {
        CurrentPage = _youTube;
        await _youTube.EnsurePlaylistsLoadedAsync();
    }

    [RelayCommand]
    private void ShowSettings()
    {
        _motherland.OpenConnection = false;
        CurrentPage = _settings;
        _ = _youTube.CheckFolderAsync();
    }

    private void OnNotificationRequested(object? sender, string message) => ShowNotification(message);

    internal async void ShowNotification(string message, bool busy = false, bool info = false, bool warning = false, bool error = false)
    {
        _notificationCancellation?.Cancel();
        _notificationCancellation?.Dispose();
        _notificationCancellation = new CancellationTokenSource();
        NotificationBusy = busy;
        NotificationInfo = info;
        NotificationWarning = warning;
        NotificationError = error;
        NotificationMessage = message;
        IsNotificationVisible = true;
        if (busy) return;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(3), _notificationCancellation.Token);
            IsNotificationVisible = false;
        }
        catch (OperationCanceledException)
        {
            // A newer notification replaced this one.
        }
    }
}
