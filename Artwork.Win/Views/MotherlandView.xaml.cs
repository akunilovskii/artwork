using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Artwork.Core.Models;
using Artwork.Core.Services;
using Microsoft.Web.WebView2.Wpf;
using Artwork.Win.ViewModels;
using Artwork.Win.Services;
using Microsoft.Web.WebView2.Core;

namespace Artwork.Win.Views;

public partial class MotherlandView : UserControl
{
    private const string Url = "https://vk.ru/music/playlist/-34035188_71224328";
    private MotherlandViewModel Model => (MotherlandViewModel)DataContext;
    private static readonly string Script = ReadScript();

    public ConnectionSettings ConnectionForm { get; } = new();

    public MotherlandView()
    {
        InitializeComponent();
        ConnectionForm.SetBinding(DataContextProperty, new System.Windows.Data.Binding("DataContext") { Source = this });
        ConnectionForm.IsVisibleChanged += (_, e) =>
        {
            if (e.NewValue is false) ConnectionForm.ResetEditor();
        };
        ConnectionForm.ConnectButton.Click += Connect;
        ConnectionForm.DirectButton.Click += Direct;
        ConnectionForm.OpenVkButton.Click += (_, _) =>
        {
            if (Browser?.CoreWebView2 == null)
                ConnectionForm.Message.Text = "VK недоступен. Проверь подключение.";
            else
                ShowLogin();
        };
    }

    private static string ReadScript(string file = "Motherland.js")
    {
        using var stream = typeof(MotherlandView).Assembly.GetManifestResourceStream("Artwork.Win.Services." + file);
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd();
    }

    private bool _active;

    private async void Open(object sender, RoutedEventArgs e)
    {
        if (_active) return;
        _active = true;
        var model = Model;
        Application.Current.Exit += OnExit;
        model.Open();
        WatchMusic(model);
        model.PropertyChanged += OnSelectionChanged;
        model.Play = Play;
        model.PlayLocal = StartLibrary;
        model.LocalTransport = LocalTransport;
        model.LoadThrough = LoadThroughAsync;

        _ = ServeAsync();
        try { await SwitchAsync(PlayerProfile.Restore()); }
        catch { model.Status = "Выбери сервер подключения заново."; }
    }

    private WebView2 Browser = null!;
    private bool _stopped;

    private PlayerProxy? _proxy;

    private async void Filter(object sender, RoutedEventArgs e)
    {
        var mode = int.Parse((string)((Button)sender).Tag);
        if (mode != 4) await LoadThroughAsync(Model.Total);
        if (IsLoaded && DataContext is MotherlandViewModel model) model.Mode = mode;
    }

    private async void SearchAll(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) await LoadThroughAsync(Model.Total);
    }

    private async void Sort(object sender, RoutedEventArgs e)
    {
        await LoadThroughAsync(Model.Total);
        if (IsLoaded && DataContext is MotherlandViewModel model)
        {
            model.NewestFirst = !model.NewestFirst;
            model.Page = 1;
        }
    }

    private FileSystemWatcher? _watcher;
    private CancellationTokenSource? _fileChange;

    private void WatchMusic(MotherlandViewModel model)
    {
        _watcher?.Dispose();
        _watcher = null;
        var folder = model.MusicFolder;
        if (Directory.Exists(folder))
        {
            try
            {
                var watcher = new FileSystemWatcher(folder)
                {
                    IncludeSubdirectories = false,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite
                };
                _watcher = watcher;
                watcher.Created += MusicChanged;
                watcher.Deleted += MusicChanged;
                watcher.Renamed += MusicChanged;
                watcher.Changed += MusicChanged;
                watcher.Error += (_, _) => Dispatcher.InvokeAsync(RefreshLibrary);
                watcher.EnableRaisingEvents = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { model.Status = "Не удалось включить наблюдение за папкой."; }
        }
        _ = model.MatchFilesAsync(true);
    }

    private void MusicChanged(object sender, FileSystemEventArgs e)
    {
        static bool MusicFile(string path) => Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".m4a";
        if (!MusicFile(e.FullPath) && !(e is RenamedEventArgs renamed && MusicFile(renamed.OldFullPath))) return;
        Dispatcher.InvokeAsync(RefreshLibrary);
    }

    private async void RefreshLibrary()
    {
        if (!IsLoaded || DataContext is not MotherlandViewModel model) return;
        _fileChange?.Cancel();
        using var change = new CancellationTokenSource();
        _fileChange = change;
        try
        {
            await Task.Delay(450, change.Token);
            await model.MatchFilesAsync(true);
            if (Window.GetWindow(this)?.DataContext is MainWindowViewModel shell && shell.Section is YouTubeViewModel)
                shell.Library.Initialize();
        }
        catch (OperationCanceledException) { }
        finally { if (_fileChange == change) _fileChange = null; }
    }

    private async void Heart(object sender, RoutedEventArgs e)
    {
        var row = ((Button)sender).DataContext as PlayerRow ?? Model.Selected;
        if (row?.LocalPath != null)
        {
            await RemoveSongDialog.ShowAsync(Window.GetWindow(this), row.Artist, row.Title, row.LocalPath);
            return;
        }
        if (row == null || row.Key != Model.Selected?.Key)
        {
            Model.Status = "Включи этот трек перед сохранением.";
            return;
        }
        SaveAudio(sender, e);
    }

    private void ShowLogin() => Model.OpenConnection = true;

    private void HideLogin(object sender, RoutedEventArgs e)
    {
        Model.OpenConnection = false;
        if (Window.GetWindow(this)?.DataContext is MainWindowViewModel shell)
            shell.ShowSettingsCommand.Execute(null);
        ConnectionForm.BringIntoView();
    }

    private void ClipStudioBackdrop(object sender, SizeChangedEventArgs e)
    {
        var panel = (Grid)sender;
        panel.Clip = new System.Windows.Media.RectangleGeometry(new Rect(e.NewSize), 11, 11);
    }

    private void ArrangeToolbar(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged) return;
        // Keep enough space for the search prompt alongside the sort and refresh buttons.
        bool inline = e.NewSize.Width >= Filters.DesiredSize.Width + 410;
        DockPanel.SetDock(Filters, inline ? Dock.Left : Dock.Top);
        SearchTools.Margin = inline ? new Thickness(12, 0, 0, 0) : new Thickness(0, 10, 0, 0);
    }

    private void ResizeTracks(object sender, SizeChangedEventArgs e)
    {
        var list = (ListBox)sender;
        if (DataContext is not MotherlandViewModel model) return;
        bool archive = model.Size == MotherlandViewModel.ArchiveSize;
        int rows = archive ? model.Size / 2 : model.Size;
        double pitch = (list.ActualHeight - 5) / rows;
        double gap = pitch < 31 ? 0 : 3;
        double height = archive ? Math.Clamp(Math.Floor(pitch) - gap - 1, 37, 50) : Math.Max(18, pitch - gap - 1);
        list.Resources["ThumbnailSize"] = Math.Clamp(Math.Floor(height - 6), 16, 40);
        list.Resources["TrackHeight"] = height;
        list.Resources["TrackMargin"] = new Thickness(0, 0, 0, gap);
    }

    private void Reload(object sender, RoutedEventArgs e)
    {
        Model.Status = "Обновляем список…";
        Navigate(sender, e);
    }

    private async void Connect(object sender, RoutedEventArgs e)
    {
        if (ConnectionForm.Servers.SelectedItem is PlayerServer server) await SwitchAsync(server, true);
        else Model.Status = "Вставь ссылку и нажми «Загрузить».";
    }

    private async void Direct(object sender, RoutedEventArgs e) => await SwitchAsync(null, true);

    private async Task SwitchAsync(PlayerServer? server, bool remember = false)
    {
        var model = Model;
        ConnectionForm.IsEnabled = false;
        ConnectionForm.Message.Text = "Подключаемся…";
        try
        {
            var proxy = server == null ? null : await server.ConnectAsync();
            if (!IsLoaded || _stopped) { proxy?.Dispose(); return; }
            if (Browser?.CoreWebView2 != null)
            {
                var previous = Browser.CoreWebView2.Environment;
                var exited = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                previous.BrowserProcessExited += (_, _) => exited.TrySetResult();
                StopPlayer();
                try { await exited.Task.WaitAsync(TimeSpan.FromSeconds(5)); }
                catch (TimeoutException) { }
            }
            if (!IsLoaded) { proxy?.Dispose(); return; }
            _proxy = proxy;
            model.VpnAvailable = proxy != null;
            model.VkAvailable = null;
            if (proxy != null)
                proxy.Exited += (_, _) => Dispatcher.InvokeAsync(() =>
                {
                    if (_proxy != proxy || _stopped) return;
                    model.VpnAvailable = model.VkAvailable = false;
                    model.Connection = "Нет связи";
                    ConnectionForm.SetActive(null);
                    ConnectionForm.Message.Text = "VPN отключён. Подключись заново.";
                });
            model.Connection = "Открываем VK…";
            Browser = new WebView2();
            Host.Children.Add(Browser);
            var port = proxy?.Port ?? 0;
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Artwork", "VKProxyProfile");
            var flags = port == 0 ? "--no-proxy-server" : $"--proxy-server=http://127.0.0.1:{port} --disable-quic";
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: folder,
                options: new CoreWebView2EnvironmentOptions(flags));
            if (!IsLoaded || DataContext is not MotherlandViewModel) return;
            await Browser.EnsureCoreWebView2Async(environment);
            if (!IsLoaded || DataContext is not MotherlandViewModel) return;
            Browser.CoreWebView2.IsMuted = model.LocalSong != null;
            model.Connection = port == 0 ? "VK напрямую" : "VK через Xray";
            _artClient = CreateArtClient();
            model.Status = "Подключаемся к VK…";
            Browser.CoreWebView2.WebResourceResponseReceived += ObserveAudio;
            Browser.CoreWebView2.IsDocumentPlayingAudioChanged += (core, _) =>
            {
                if (core is CoreWebView2 current && IsLoaded && model.LocalSong == null)
                    PlayButton.Tag = current.IsDocumentPlayingAudio ? "playing" : null;
            };
            Browser.CoreWebView2.NavigationStarting += (_, _) => { model.VkAvailable = null; if (model.LocalSong == null) UpdatePosition(0, 0); };
            Browser.CoreWebView2.WebMessageReceived += async (source, message) =>
            {
                if (!IsLoaded || DataContext is not MotherlandViewModel || source != Browser?.CoreWebView2 ||
                    message.Source.Split('?')[0] != Url) return;
                var json = message.WebMessageAsJson;
                if (json == "\"ready\"") await ImportAsync();
                else if (model.LocalSong == null && json.StartsWith('{'))
                {
                    using var data = JsonDocument.Parse(json);
                    var root = data.RootElement;
                    if (root.TryGetProperty("playingTitle", out var title) && title.ValueKind == JsonValueKind.String &&
                        root.TryGetProperty("artist", out var artist) && artist.ValueKind == JsonValueKind.String)
                    {
                        var matches = model.Rows.Where(r => r.Title == title.GetString() && r.Artist == artist.GetString()).Take(2).ToList();
                        if (matches.Count == 1 && matches[0].Key != model.Selected?.Key)
                        {
                            model.Selected = matches[0];
                            _requested = matches[0].Track;
                        }
                        return;
                    }
                    if (root.TryGetProperty("covers", out var covers) && covers.ValueKind == JsonValueKind.Array &&
                        root.TryGetProperty("key", out var key) && key.ValueKind == JsonValueKind.String)
                    {
                        await DisplayCoverAsync(key.GetString(), covers);
                        return;
                    }
                    if (root.TryGetProperty("position", out var time) && time.ValueKind == JsonValueKind.Number &&
                        root.TryGetProperty("duration", out var length) && length.ValueKind == JsonValueKind.Number)
                        UpdatePosition(time.GetDouble(), length.GetDouble());
                }
            };
            var resume = model.ResumeCount;
            await Browser.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(
                 $"window.artworkResume = {resume};" + ReadScript("PlayerPage.js"));
            Browser.CoreWebView2.NavigationCompleted += async (_, result) =>
            {
                if (!IsLoaded || DataContext is not MotherlandViewModel) return;
                if (!result.IsSuccess) model.VkAvailable = false;
                if (!result.IsSuccess) model.Status = $"VK недоступен ({result.WebErrorStatus})";
                else
                {
                    await ApplyVolumeAsync();
                    if (Browser.Source.AbsolutePath != new Uri(Url).AbsolutePath)
                    {
                        model.VkAvailable = false;
                        if (SectionContent.Content == null) ShowLogin();
                        model.Status = "Войди в VK, затем вернись к музыке.";
                    }
                }
            };
            ConnectionForm.SetActive(server);
            Browser.CoreWebView2.Navigate(Url);
            if (remember)
            {
                model.OpenConnection = false;
                try { PlayerProfile.Remember(server); }
                catch { model.Status = "Не удалось запомнить подключение."; }
            }
        }
        catch
        {
            if (model.Connection == "Открываем VK…") { StopPlayer(); ConnectionForm.SetActive(null); model.Connection = "Нет связи"; }
            if (Browser?.CoreWebView2 == null) model.VpnAvailable = model.VkAvailable = false;
            ConnectionForm.Message.Text = model.Status = "Не удалось запустить плеер. Проверь подключение.";
        }
        finally { ConnectionForm.IsEnabled = true; }
    }

    private void StopPlayer()
    {
        if (_localPlayer == null)
        {
            UpdatePosition(0, 0);
            ResetCover();
        }
        StopThumbnails();
        _sources.Clear();
        Host.Children.Clear();
        Browser?.Dispose();
        Browser = null!;
        _proxy?.Dispose();
        _proxy = null;
    }

    private void OnExit(object sender, ExitEventArgs e)
    {
        _stopped = true;
        ReleaseLocal();
        StopPlayer();
    }

    private async void Close(object sender, RoutedEventArgs e)
    {
        // Fluent theme changes may reattach the same view during layout.
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Loaded);
        if (IsLoaded || !_active) return;
        _active = false;
        ReleaseLocal();
        _watcher?.Dispose();
        _watcher = null;
        _fileChange?.Cancel();
        _control?.Cancel();
        _control?.Dispose();
        _control = null;
        _pendingPage?.TrySetCanceled();
        if (Application.Current != null) Application.Current.Exit -= OnExit;
        if (DataContext is MotherlandViewModel model)
        {
            model.Connection = "";
            model.PropertyChanged -= OnSelectionChanged;
            model.Play = null;
            model.PlayLocal = null;
            model.LocalTransport = null;
            model.LoadThrough = null;
        }
        StopPlayer();
    }

    private void Navigate(object sender, RoutedEventArgs e) => Browser?.CoreWebView2?.Navigate(Url);

    private TaskCompletionSource<bool>? _pendingPage;

    private async void ChangePage(object sender, RoutedEventArgs e) =>
        await GoToPageAsync(((Button)sender).Tag switch
        {
            int number => number,
            "previous" => Model.Page - 1,
            _ => Model.Page + 1
        });

    private async Task GoToPageAsync(int page)
    {
        if (page < 1 || page > Model.PageCount || _pendingPage != null || page == Model.Page) return;
        int target = Math.Min(page * Model.Size, Model.Total);
        if (Model.Mode == 4 && Model.Query.Length == 0) await LoadThroughAsync(target);
        if (!IsLoaded || DataContext is not MotherlandViewModel || (page - 1) * Model.Size >= Model.Rows.Count) return;
        Model.Page = page;
        if (Tracks.Items.Count > 0) Tracks.ScrollIntoView(Tracks.Items[0]);
    }

    private async Task LoadThroughAsync(int target)
    {
        if (_pendingPage == null && target > Model.Loaded)
        {
            PageStrip.IsEnabled = false;
            Model.Status = "Загружаем страницу…";
            var pending = _pendingPage = new(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                await Browser.ExecuteScriptAsync($"window.loadArtworkPage?.({target})");
                await pending.Task.WaitAsync(TimeSpan.FromSeconds(45));
            }
            catch { if (IsLoaded && DataContext is MotherlandViewModel) Model.Status = "VK не вернул страницу. Попробуй ещё раз."; return; }
            finally { _pendingPage = null; PageStrip.IsEnabled = true; }
        }
    }

    private bool _updatingTime;
    private bool _draggingTime;

    private static string FormatTime(double seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

    private void PreviewPosition(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (Timeline.Template.FindName("PART_Track", Timeline) is Track track)
        {
            var time = track.ValueFromPoint(e.GetPosition(track));
            if (double.IsFinite(time)) Timeline.ToolTip = FormatTime(Math.Clamp(time, 0, Timeline.Maximum));
        }
    }

    private void UpdatePosition(double position, double duration)
    {
        if (_draggingTime || !double.IsFinite(position) || !double.IsFinite(duration) || duration < 0) return;
        _updatingTime = true;
        Timeline.IsEnabled = duration > 0;
        Timeline.Maximum = duration > 0 ? duration : 1;
        Timeline.Value = Math.Clamp(position, 0, duration);
        ElapsedLabel.Text = FormatTime(Timeline.Value);
        DurationLabel.Text = FormatTime(duration);
        _updatingTime = false;
    }

    private void StartSeek(object sender, DragStartedEventArgs e) => _draggingTime = true;

    private async void FinishSeek(object sender, DragCompletedEventArgs e)
    {
        _draggingTime = false;
        if (!e.Canceled) await SeekAsync();
    }

    private async void ChangePosition(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingTime || !IsLoaded) return;
        ElapsedLabel.Text = FormatTime(e.NewValue);
        if (!_draggingTime) await SeekAsync();
    }

    private async Task SeekAsync()
    {
        if (!Timeline.IsEnabled) return;
        if (_localPlayer != null)
        {
            _localPlayer.Position = TimeSpan.FromSeconds(Timeline.Value);
            return;
        }
        if (Browser?.CoreWebView2 == null) return;
        try
        {
            var result = await Browser.ExecuteScriptAsync($"window.artworkSeek?.({JsonSerializer.Serialize(Timeline.Value)})");
            if (result != "true" && DataContext is MotherlandViewModel model)
                model.Status = "Для этого трека перемотка недоступна.";
        }
        catch (InvalidOperationException) { }
    }

    private async void AdjustVolume(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_localPlayer != null) _localPlayer.Volume = e.NewValue / 100;
        if (IsLoaded && Browser?.CoreWebView2 != null) await ApplyVolumeAsync();
    }

    private async Task ApplyVolumeAsync()
    {
        if (DataContext is not MotherlandViewModel model || Browser?.CoreWebView2 == null) return;
        try { await Browser.ExecuteScriptAsync($"window.artworkVolume?.({model.Volume}/100)"); }
        catch (InvalidOperationException) { }
    }

    private async Task ImportAsync()
    {
        if (DataContext is not MotherlandViewModel model) return;
        try
        {
            var json = await Browser.ExecuteScriptAsync(Script + "(null)");
            if (!IsLoaded) return;
            if (json == "null") { model.VkAvailable = false; model.Status = "Для входа открой VK в настройках."; return; }
            var batch = JsonSerializer.Deserialize<MotherlandBatch>(json);
            model.VkAvailable = batch?.Tracks.Count > 0;
            if (batch == null) model.Status = "Выбери сортировку по дате добавления.";
            else
            {
                model.Import(batch);
                _pendingPage?.TrySetResult(true);
                await RequestCoverAsync();
            }
        }
        catch (Exception ex) { model.VkAvailable = false; model.Status = ex.Message; }
    }

    private DateTime _lastClick;

    private async void Listen(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: PlayerRow { Available: true } row }) return;
        Model.Selected = row;
        Tracks.Focus();
        if (_requested?.Id == row.Id &&
            DateTime.UtcNow - _lastClick < TimeSpan.FromMilliseconds(500)) return;
        _lastClick = DateTime.UtcNow;
        await PlayTrack(row.Id, true);
    }

    private Task Play(string id) => PlayTrack(id, false);

    private async Task PlayTrack(string id, bool startOnly)
    {
        var model = Model;
        if (model.LocalSong != null)
        {
            StopLibrary();
            startOnly = true;
        }
        try
        {
            if (id.Length == 0) { model.Status = "Трек недоступен в VK."; return; }
            _requested = model.Selected?.Track;
            var result = await Browser.ExecuteScriptAsync(Script + $"({JsonSerializer.Serialize(id)}, {JsonSerializer.Serialize(startOnly)})");
            model.Status = result == "true" ? "" :
                "Трека нет в загруженной части. Обнови список.";
        }
        catch (Exception ex) { model.Status = ex.Message; }
    }

    private void Reveal(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox { SelectedItem: PlayerRow row } list && DataContext is MotherlandViewModel model)
        {
            model.Selected = row;
            list.ScrollIntoView(row);
        }
    }
}
