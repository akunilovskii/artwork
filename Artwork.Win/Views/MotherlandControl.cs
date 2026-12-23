using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Artwork.Win.Services;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private CancellationTokenSource? _control;

    private async Task ServeAsync()
    {
        if (!Environment.GetCommandLineArgs().Contains("--control")) return;
        _control = new CancellationTokenSource();
        try { await PlayerControl.ListenAsync(ExecuteAsync, _control.Token); }
        catch (IOException) { if (IsLoaded) Model.Status = "Локальное управление недоступно"; }
    }

    private async Task<object> ExecuteAsync(string request)
    {
        if (!IsLoaded || DataContext == null) return new { error = "Player closed" };
        var parts = request.Split(' ', 2);
        var value = parts.Length > 1 ? parts[1] : "";
        int.TryParse(value, out var number);
        var vm = Model;
        var shell = (MainWindow)Window.GetWindow(this);
        switch (parts[0])
        {
            case "status": break;
            case "section" when value is "library" or "settings" or "youtube" or "music":
                var navigation = (MainWindowViewModel)shell.DataContext;
                switch (value)
                {
                    case "library": navigation.ShowScanCommand.Execute(null); break;
                    case "settings": navigation.ShowSettingsCommand.Execute(null); break;
                    case "youtube": await navigation.ShowYouTubeCommand.ExecuteAsync(null); break;
                    default: navigation.ShowMotherlandCommand.Execute(null); break;
                }
                await Dispatcher.InvokeAsync(UpdateLayout);
                break;
            case "connection":
                ((MainWindowViewModel)shell.DataContext).ShowConnectionCommand.Execute(null);
                return new { settings = ConnectionForm.IsVisible, login = LoginPanel.IsVisible, active = ConnectionForm.Summary.IsVisible,
                    named = ConnectionForm.ActiveName.Text is not ("" or "Сохранённый сервер"),
                    sourceSaved = ConnectionForm.AddressLabel.Text != "Адрес сервера",
                    addressShown = ConnectionForm.ActiveAddress.Text.Contains("://") };
            case "seek" when Timeline.IsEnabled && int.TryParse(value, out var seconds) && seconds >= 0 && seconds <= Timeline.Maximum:
                Timeline.Value = seconds;
                break;
            case "toast" when Environment.GetCommandLineArgs().Contains("--preview"):
                ((MainWindowViewModel)shell.DataContext).ShowNotification(value switch
                {
                    "busy" => "Сохраняем MP3…",
                    "saved" => "MP3 сохранён",
                    _ => SettingsViewModel.SavedMessage
                }, busy: value == "busy");
                break;
            case "skin" when value is "archive" or "studio":
                shell.SetAppearance(shell.Look with { Archive = value == "archive" });
                break;
            case "theme" when value is "dark" or "light":
                shell.SetAppearance(shell.Look with { Dark = value == "dark" });
                break;
            case "page" when number >= 1 && number <= vm.PageCount: await GoToPageAsync(number); break;
            case "volume" when int.TryParse(value, out var level) && level >= 0 && level <= 100:
                vm.Volume = level; await ApplyVolumeAsync(); break;
            case "window" when value is "maximize" or "restore":
                Window.GetWindow(this).WindowState = value == "maximize" ? WindowState.Maximized : WindowState.Normal;
                break;
            case "check-audio": return await ExportAsync(false);
            case "search": if (value.Length > 0) await LoadThroughAsync(vm.Total); vm.Query = value; break;
            case "close-preview" when Environment.GetCommandLineArgs().Contains("--preview"):
                _ = Dispatcher.InvokeAsync(() => Window.GetWindow(this)?.Close(), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                return new { closed = true };
            case "tracks":
                return vm.Rows.Select((t, i) => new { index = i + 1, t.Artist, t.Title, t.Available, t.Id, saved = t.LocalPath != null })
                    .Skip(Math.Max(0, number - 1)).Take(100).ToArray();
            case "click" when number > 0 && number <= vm.Rows.Count:
                if (Tracks.ItemContainerGenerator.ContainerFromItem(vm.Rows[number - 1]) is not ListBoxItem item ||
                    VisualTreeHelper.GetChildrenCount(item) == 0 ||
                    VisualTreeHelper.GetChild(item, 0) is not Border { Child: ContentPresenter presenter } ||
                    Tracks.ItemTemplate.FindName("TrackAction", presenter) is not Button { IsEnabled: true } action)
                    return new { error = "Track is not visible or available" };
                action.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                break;
            case "select" when number > 0 && number <= vm.Rows.Count:
                vm.Selected = vm.Rows[number - 1]; break;
            case "filter" when value is "all" or "new" or "favorites" or "unavailable" or "skipped":
                if (value != "all") await LoadThroughAsync(vm.Total);
                vm.Mode = Array.IndexOf(new[] { "new", "favorites", "unavailable", "skipped", "all" }, value); break;
            case "sort" when value is "oldest" or "newest": await LoadThroughAsync(vm.Total); vm.NewestFirst = value == "newest"; break;
            case "previous": case "next":
                await vm.MoveCommand.ExecuteAsync(parts[0] == "previous" ? "back" : "next"); break;
            case "skip": case "reset": await vm.DecideCommand.ExecuteAsync(parts[0]); break;
            case "toggle" when vm.Selected != null: await Play(vm.Selected.Id); break;
            case "pause": await Browser.ExecuteScriptAsync(PauseScript); break;
            case "import": await ImportAsync(); break;
            case "refresh": Browser.CoreWebView2?.Navigate(Url); break;
            case "snapshot": return Snapshot();
            case "layout" when value is "library" or "settings" or "youtube" or "dialog" or "connection" or "sync":
                return LayoutPreview(value);
            case "size" when value is "compact" or "normal":
                var window = Window.GetWindow(this);
                window.Width = value == "compact" ? 960 : 1280;
                window.Height = value == "compact" ? 640 : 800;
                break;
            default: return new { error = "Unknown command or invalid argument" };
        }

        var vk = Browser?.CoreWebView2 == null ? null :
            JsonSerializer.Deserialize<JsonElement?>(await Browser.ExecuteScriptAsync(StateScript));
        return new
        {
            section = ((MainWindowViewModel)shell.DataContext).PageName,
            mountedViews = SectionContent.Children.OfType<System.Windows.Controls.ContentPresenter>()
                .Count(p => p.IsVisible && VisualTreeHelper.GetChildrenCount(p) > 0),
            playerVisible = PlayerPanel.IsVisible, playlistVisible = Playlist.IsVisible,
            panelWidth = PlayerPanel.ActualWidth, panelHeight = PlayerPanel.ActualHeight,
            songState = SectionContent.Content switch
            {
                ScanViewModel scan => scan.Songs.Message,
                YouTubeViewModel youtube => youtube.Songs.Message,
                _ => ""
            },
            songs = SectionContent.Content switch
            {
                ScanViewModel scan => scan.Songs.Items.Length,
                YouTubeViewModel youtube => youtube.Songs.Items.Length,
                _ => 0
            },
            appearance = shell.Look.ToString(), pid = Environment.ProcessId, windowState = Window.GetWindow(this)?.WindowState.ToString(), vm.Page, vm.PageCount, vm.Volume, sources = _sources.Count, duration = vm.Selected?.Track.Seconds, audio = Browser?.CoreWebView2?.IsDocumentPlayingAudio, vm.Mode, vm.NewestFirst, count = vm.Rows.Count,
            thumbnails = vm.VisibleRows.Count(r => r.Thumbnail != null),
            cover = _coverWidth, saved = vm.Rows.Count(r => r.LocalPath != null),
            position = Timeline.Value, length = Timeline.Maximum, canSeek = Timeline.IsEnabled,
            shell.ActualWidth, shell.ActualHeight,
            visible = vm.VisibleRows.Count(), first = vm.VisibleRows.FirstOrDefault()?.Number,
            selected = vm.Selected == null ? 0 : vm.Rows.IndexOf(vm.Selected) + 1,
            track = vm.Selected?.Label, vm.Summary, vm.Status, vk
        };
    }

    private static FrameworkElement PreviewDialog()
    {
        var dialog = new AppDialog("Записать обложки в файлы?", "Будут обновлены обложки в выбранных файлах.", true);
        var body = (FrameworkElement)dialog.Content;
        body.DataContext = dialog.DataContext;
        dialog.Content = null;
        dialog.Close();
        body.Width = 430;
        body.VerticalAlignment = VerticalAlignment.Center;
        return body;
    }

    private static ConnectionSettings PreviewConnection()
    {
        var view = new ConnectionSettings { DataContext = new { Connection = "VK через Xray" } };
        view.SetActive(new Artwork.Core.Services.PlayerServer("Россия · Москва", "{}", "https://example.org/sample"));
        return view;
    }

    private static object PreviewSongs(bool sync = false)
    {
        var songs = new SongCollection("")
        {
            Items = Enumerable.Range(1, 14).Select(i => new SongItem(i, $"Композиция {i}",
                $"Исполнитель {i}", "3:15", null)).ToArray()
        };
        songs.ToolsOpen = sync;
        return new
        {
            Songs = songs, MusicFolder = "Музыка", FolderStatus = "Доступна", FolderAvailable = true,
            MatchHint = "Найди треки из медиатеки, которых ещё нет в плейлисте.",
            Playlists = new[] { new { Name = "Подборка" } }
        };
    }

    private object LayoutPreview(string page)
    {
        FrameworkElement view = page switch
        {
            "connection" => PreviewConnection(),
            "library" => new ScanView { DataContext = PreviewSongs() },
            "settings" => new SettingsView(),
            "sync" => new YouTubeView { DataContext = PreviewSongs(true) },
            "youtube" => new YouTubeView { DataContext = PreviewSongs() },
            _ => PreviewDialog()
        };
        var root = new System.Windows.Controls.Border
        {
            Child = view,
            Background = (Brush)FindResource("AppCanvasBrush"),
            Width = Playlist.ActualWidth + 32, Height = Playlist.ActualHeight + 18
        };
        System.Windows.Documents.TextElement.SetForeground(root, (Brush)FindResource("Ink"));
        root.Measure(new Size(root.Width, root.Height));
        root.Arrange(new Rect(0, 0, root.Width, root.Height));
        root.UpdateLayout();
        return Render(root);
    }

    // Render WPF only. The native browser surface and account dialogs stay out of the image.
    private object Snapshot()
    {
        if (Private.IsVisible || SectionContent.Content != null) return new { error = "Private panel open" };
        var root = (FrameworkElement)Window.GetWindow(this).Content;
        return Render(root);
    }

    private static object Render(FrameworkElement root)
    {
        var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var buffer = new MemoryStream();
        encoder.Save(buffer);
        return new { png = Convert.ToBase64String(buffer.ToArray()) };
    }

    private const string PauseScript = """
        (() => {
          if (location.hostname !== 'vk.ru' || location.pathname !== '/music/playlist/-34035188_71224328') return;
          [...document.querySelectorAll('button,[role=button]')].find(e=>/^(Приостановить|Пауза|Pause)$/.test(e.innerText))?.click();
        })()
        """;

    private const string StateScript = """
        (() => {
          if (location.hostname !== 'vk.ru' || location.pathname !== '/music/playlist/-34035188_71224328') return {library:false};
          const rows = [...document.querySelectorAll('[aria-disabled]')].filter(e=>e.querySelector('a[href*="/audio"]'));
          const player = [...document.querySelectorAll('button,[role=button]')].find(e=>/^(Приостановить|Воспроизвести|Пауза|Pause|Play)$/.test(e.innerText));
          const active = rows.find(e=>e.parentElement.parentElement.querySelector(':scope > [role=button]')?.ariaLabel?.match(/пауза|приостановить|pause/i));
          const media = navigator.mediaSession?.metadata;
          return {library:true, rows:document.querySelectorAll('[aria-disabled]').length,
            level:window.artworkVolume?.(), title:media?.title, artist:media?.artist, loaded:rows.length, playing:player ? /^(Приостановить|Пауза|Pause)$/.test(player.innerText) : null,
            current:active?.querySelector('a[href*="/audio"]')?.pathname.match(/^\/audio(-?\d+_\d+)/)?.[1] || null};
        })()
        """;
}
