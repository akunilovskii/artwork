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
        RefreshHeader();
    }

    private readonly List<Operation> _operations = [];

    private sealed class Operation(MainWindowViewModel owner, string message) : IDisposable
    {
        public string Message => message;
        public void Dispose()
        {
            if (owner._operations.Remove(this)) owner.RefreshHeader();
        }
    }

    internal IDisposable BeginOperation(string message)
    {
        var operation = new Operation(this, message);
        _operations.Add(operation);
        RefreshHeader();
        return operation;
    }

    private string? Activity
    {
        get
        {
            if (NotificationBusy) return NotificationMessage;
            if (CurrentPage == _youTube)
            {
                if (_youTube.IsBusy && _youTube.ProgressMessage.Length > 0) return _youTube.ProgressMessage;
                if (_youTube.Songs.IsLoading) return "Загружаем плейлист…";
                if (_scan.Songs.IsLoading) return "Читаем медиатеку…";
            }
            if (CurrentPage == _settings && _settings.IsBusy)
                return _settings.AuthorizeYouTubeCommand.IsRunning ? "Входим в YouTube…" : "Проверяем MP3…";
            return _operations.LastOrDefault()?.Message;
        }
    }

    public bool HeaderBusy => Activity != null;
    public bool HeaderVisible => HeaderBusy || IsNotificationVisible;
    public string HeaderText => Activity ?? NotificationMessage;

    private void RefreshHeader()
    {
        OnPropertyChanged(nameof(HeaderText));
        OnPropertyChanged(nameof(HeaderBusy));
        OnPropertyChanged(nameof(HeaderVisible));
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
        _settings.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(_settings.IsBusy)) RefreshHeader(); };
        _settings.AuthorizeYouTubeCommand.PropertyChanged += (_, _) => RefreshHeader();
        _youTube.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(_youTube.IsBusy) or nameof(_youTube.ProgressMessage)) RefreshHeader();
        };
        foreach (var songs in new[] { _scan.Songs, _youTube.Songs })
            songs.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(songs.IsLoading)) RefreshHeader(); };
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(NotificationMessage) or nameof(NotificationBusy) or nameof(IsNotificationVisible))
                RefreshHeader();
        };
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
