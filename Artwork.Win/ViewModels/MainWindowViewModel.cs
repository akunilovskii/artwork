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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayerMounted))]
    private object workspace;
    public bool PlayerMounted => Workspace == _motherland;
    public object? Section => CurrentPage == _motherland ? null : CurrentPage;

    partial void OnCurrentPageChanged(object value)
    {
        // Once opened, keep the same WebView and player mounted across sections.
        if (Workspace != _motherland) Workspace = value;
        if (value != _motherland) _motherland.OpenConnection = false;
    }

    [ObservableProperty]
    private string notificationMessage = string.Empty;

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
        _scan = scan;
        _youTube = youTube;
        _settings = settings;
        currentPage = workspace = scan;
        dialogs.NotificationRequested += OnNotificationRequested;
    }

    [RelayCommand]
    private void ShowMotherland()
    {
        _motherland.OpenConnection = false;
        CurrentPage = _motherland;
    }

    [RelayCommand]
    private void ShowConnection()
    {
        _motherland.OpenConnection = true;
        CurrentPage = _motherland;
    }

    [RelayCommand]
    private void ShowScan()
    {
        _scan.Initialize();
        CurrentPage = _scan;
    }

    [RelayCommand]
    private async Task ShowYouTubeAsync()
    {
        CurrentPage = _youTube;
        await _youTube.EnsurePlaylistsLoadedAsync();
    }

    [RelayCommand]
    private void ShowSettings() => CurrentPage = _settings;

    private void OnNotificationRequested(object? sender, string message) => ShowNotification(message);

    internal async void ShowNotification(string message)
    {
        _notificationCancellation?.Cancel();
        _notificationCancellation = new CancellationTokenSource();
        NotificationMessage = message;
        IsNotificationVisible = true;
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
