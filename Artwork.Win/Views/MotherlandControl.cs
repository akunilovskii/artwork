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
        if (!int.TryParse(value, out var number)) number = 0;
        var vm = Model;
        var shell = (MainWindow)Window.GetWindow(this);
        switch (parts[0])
        {
            case "status": break;
            case "catalog" when value is "open" or "status" or "close":
                if (value == "open")
                {
                    CatalogPanel.Visibility = Visibility.Visible;
                    await LoadCatalogAsync(true);
                }
                else if (value == "close") CloseCatalog(this, new RoutedEventArgs());
                return new
                {
                    visible = CatalogPanel.IsVisible, total = _catalogRows.Count(x => x.Active),
                    saved = _catalogRows.Count(x => !x.CanReject), rejected = _catalogRows.Count(x => x.Rejected),
                    page = CatalogRange.Text, notice = CatalogSummary.Text,
                    candidates = _candidateCount, selected = _vkChoice,
                    covers = _catalogRows.Count(x => x.Thumbnail != null)
                };
            case "settings-check" when Environment.GetCommandLineArgs().Contains("--preview") &&
                SectionContent.Content is SettingsViewModel form && FindChild<SettingsView>(SectionContent) is { } settings:
                var initial = settings.SaveButton.IsEnabled;
                bool summary = settings.FolderSummary.IsVisible && !settings.FolderEditor.IsVisible && settings.Mp3Summary.IsVisible && settings.YouTubeSummary.IsVisible &&
                    !settings.Mp3Editor.IsVisible && !settings.YouTubeEditor.IsVisible;
                var savedFolder = form.MusicFolder;
                form.ToggleFolderEditorCommand.Execute(null);
                form.ToggleMp3EditorCommand.Execute(null);
                form.ToggleYouTubeEditorCommand.Execute(null);
                settings.UpdateLayout();
                bool editing = settings.FolderEditor.IsVisible && !settings.FolderSummary.IsVisible && settings.Mp3Editor.IsVisible && settings.YouTubeEditor.IsVisible &&
                    !settings.Mp3Summary.IsVisible && !settings.YouTubeSummary.IsVisible;
                bool paired = settings.RedirectInput.TranslatePoint(new Point(), settings).Y ==
                    settings.SecretInput.TranslatePoint(new Point(), settings).Y;
                var quality = form.JpegQuality;
                var size = form.ArtworkSize;
                settings.QualityInput.SetCurrentValue(Slider.ValueProperty, quality == 90 ? 85d : 90d);
                form.StepArtworkSizeCommand.Execute(size == 4096 ? "down" : "up");
                form.MusicFolder = "preview";
                form.ToggleFolderEditorCommand.Execute(null);
                bool controls = form.MusicFolder == savedFolder && form.JpegQuality != quality &&
                    form.ArtworkSize != size && settings.SaveButton.IsEnabled;
                var original = form.FilenamePattern;
                form.FilenamePattern += " ";
                var changed = settings.SaveButton.IsEnabled;
                var secret = form.YouTubeClientSecret;
                settings.SecretInput.Password = "preview";
                form.ToggleYouTubeEditorCommand.Execute(null);
                form.ToggleYouTubeEditorCommand.Execute(null);
                bool isolated = form.FilenamePattern != original && form.YouTubeClientSecret == secret &&
                    settings.SecretInput.Password == secret;
                form.ToggleYouTubeEditorCommand.Execute(null);
                settings.SizeInput.Text = "abc";
                form.ToggleMp3EditorCommand.Execute(null);
                settings.UpdateLayout();
                bool canceled = form.ArtworkSize == size && form.JpegQuality == quality && settings.SizeInput.Text == form.ArtworkSize.ToString() && form.FilenamePattern == original;
                var restored = settings.SaveButton.IsEnabled;
                var scroll = settings.Scroller;
                scroll.ScrollToTop();
                settings.UpdateLayout();
                var offsets = new List<double>();
                foreach (var target in new UIElement[] { settings.Mp3Edit, ConnectionForm.OpenVkButton,
                    ConnectionForm.VpnSection, settings.YouTubeSection })
                {
                    target.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice,
                        Environment.TickCount, -120) { RoutedEvent = PreviewMouseWheelEvent });
                    settings.UpdateLayout();
                    offsets.Add(scroll.VerticalOffset);
                }
                return new { initial, changed, restored, summary, editing, paired, isolated, controls, canceled, scroll.ScrollableHeight, offsets };
            case "taskbar-check" when Environment.GetCommandLineArgs().Contains("--preview") && _flyout != null:
                return new { shown = await _flyout.PreviewAsync(), buttons = _taskbarControls?.ThumbButtonInfos.Select(item => item.Description) };
            case "service" when value is "Folder" or "YouTube" or "VK" or "VPN":
                if (shell.FindName(value) is not Button button) return new { error = "Icon unavailable" };
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Dispatcher.InvokeAsync(UpdateLayout, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                return new { settings = SectionContent.Content is SettingsViewModel,
                    offset = FindChild<SettingsView>(SectionContent)?.Scroller.VerticalOffset, button.ToolTip };
            case "remove-check" when Environment.GetCommandLineArgs().Contains("--preview") &&
                SectionContent.Content is YouTubeViewModel library && number > 0 && number <= library.Library.Items.Length:
                return await RemoveSongDialog.PreviewChoiceAsync((MainWindowViewModel)shell.DataContext, library.Library.Items[number - 1]);
            case "section" when value is "library" or "settings" or "youtube" or "music":
                var navigation = (MainWindowViewModel)shell.DataContext;
                switch (value)
                {
                    case "settings": navigation.ShowSettingsCommand.Execute(null); break;
                    case "library": case "youtube": await navigation.ShowLibraryCommand.ExecuteAsync(null); break;
                    default: navigation.ShowMotherlandCommand.Execute(null); break;
                }
                await Dispatcher.InvokeAsync(UpdateLayout);
                break;
            case "picker" when SectionContent.Content is YouTubeViewModel && value is "open" or "close":
                var picker = FindChild<LibraryView>(SectionContent)?.Picker;
                if (picker == null) return new { error = "Open YouTube Music first" };
                var face = FindChild<System.Windows.Controls.Primitives.ToggleButton>(picker);
                if (face != null && picker.IsDropDownOpen != (value == "open"))
                    ((System.Windows.Automation.Provider.IToggleProvider)new System.Windows.Automation.Peers.ToggleButtonAutomationPeer(face)).Toggle();
                await Dispatcher.InvokeAsync(UpdateLayout, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
                return new { picker.IsEnabled, picker.IsDropDownOpen, count = picker.Items.Count, buttonWidth = face?.ActualWidth, fieldWidth = picker.ActualWidth,
                    rendered = picker.Items.Cast<object>().Count(item => picker.ItemContainerGenerator.ContainerFromItem(item) is ComboBoxItem { ActualHeight: > 0 }),
                    width = popup?.Child.RenderSize.Width, height = popup?.Child.RenderSize.Height };
            case "youtube-state":
                return _preview == null ? new { open = false } : await _preview.StateAsync();
            case "youtube-close":
                _preview?.Close();
                break;
            case "library-play" or "youtube-play" or "verify-test" when
                (parts[0] != "verify-test" || Environment.GetCommandLineArgs().Contains("--preview")) && SectionContent.Content is YouTubeViewModel scan && number > 0:
                if (scan.DisplaySongs.Visible.ElementAtOrDefault(number - 1) is not { } local)
                    return new { error = "Unknown library row" };
                var list = FindChild<LibraryView>(SectionContent);
                var rows = list == null ? null : FindChild<SongList>(list)?.Songs;
                if (rows == null) return new { error = "Open the library first" };
                rows.ScrollIntoView(local);
                rows.UpdateLayout();
                if (rows.ItemContainerGenerator.ContainerFromItem(local) is not ListBoxItem container)
                    return new { error = "Row unavailable" };
                var songPresenter = FindChild<ContentPresenter>(container);
                var sourceName = parts[0] == "verify-test" ? "Verify" : parts[0] == "youtube-play" && local.LocalPath != null ? "Remote" : "PrimaryPlay";
                if (songPresenter?.ContentTemplate?.FindName(sourceName, songPresenter) is not Button { IsVisible: true, IsEnabled: true } play)
                    return new { error = "Source unavailable" };
                if (sourceName == "Verify") play.Command.Execute(play.CommandParameter);
                else play.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                break;
            case "suggest" when SectionContent.Content is YouTubeViewModel target:
                var fields = value.Split(' ', 2);
                if (fields.Length != 2 || !int.TryParse(fields[0], out var rowNumber) ||
                    JsonSerializer.Deserialize<Artwork.Core.Configuration.YouTubeSuggestion>(fields[1]) is not { } suggestion)
                    return new { error = "Expected library number and suggestion" };
                return new { saved = target.Suggest(rowNumber, suggestion) };
            case "suggestions" when SectionContent.Content is YouTubeViewModel catalog:
                return catalog.DisplaySongs.Visible.Where(row => row.Candidate != null)
                    .Select(row => new { row.Number, row.VideoId, row.RemoteTitle, row.RemoteArtist, row.Review, row.PlaylistStatus });
            case "compare" when SectionContent.Content is YouTubeViewModel music:
                if (value == "find" && music.CanFind) _ = music.DiscoverCommand.ExecuteAsync(null);
                else if (Enum.TryParse<PlaylistView>(value, true, out var scope)) music.Scope = scope;
                break;
            case "connection":
                ((MainWindowViewModel)shell.DataContext).ShowSettingsCommand.Execute(null);
                await Dispatcher.InvokeAsync(UpdateLayout);
                ConnectionForm.BringIntoView();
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
            case "check-audio": return (await ExportAsync(false)).Message;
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
                await ApplyFilterAsync(Array.IndexOf(new[] { "new", "favorites", "unavailable", "skipped", "all" }, value)); break;
            case "sort" when value is "oldest" or "newest": await LoadThroughAsync(vm.Total); vm.NewestFirst = value == "newest"; break;
            case "previous": case "next":
                await vm.MoveCommand.ExecuteAsync(parts[0] == "previous" ? "back" : "next"); break;
            case "skip": case "reset": await vm.DecideCommand.ExecuteAsync(parts[0]); break;
            case "toggle": await vm.ToggleCommand.ExecuteAsync(null); break;
            case "pause" when _localPlayer != null: SetLocalPlaying(false); break;
            case "pause" when Browser?.CoreWebView2 != null: await RunVkAsync(PauseScript); break;
            case "import": await ImportAsync(); break;
            case "refresh": Navigate(this, new RoutedEventArgs()); break;
            case "snapshot": return Snapshot();
            case "layout" when value is "settings-edit" or "library" or "settings" or "youtube" or "dialog" or "connection" or "sync" or "empty":
                return LayoutPreview(value);
            case "size" when value is "compact" or "normal":
                var window = Window.GetWindow(this);
                window.Width = value == "compact" ? 960 : 1280;
                window.Height = value == "compact" ? 640 : 800;
                break;
            default: return new { error = "Unknown command or invalid argument" };
        }

        var vk = Browser?.CoreWebView2 == null || Browser.CoreWebView2.IsSuspended || _suspending != null ? null :
            JsonSerializer.Deserialize<JsonElement?>(await Browser.CoreWebView2.ExecuteScriptAsync(StateScript));
        return new
        {
            firstRowsMs = _firstRowsMs, idleState = _idleState, onlineRows = _onlineRows, suspended = Browser?.CoreWebView2?.IsSuspended,
            loading = ((MainWindowViewModel)shell.DataContext).HeaderBusy, vm.Preparing,
            rowHeight = (Tracks.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem)?.ActualHeight,
            services = new
            {
                folder = ((MainWindowViewModel)shell.DataContext).YouTube.FolderReady,
                youtube = ((MainWindowViewModel)shell.DataContext).YouTube.AccountAvailable,
                vk = vm.VkAvailable, vpn = vm.VpnAvailable
            },
            section = ((MainWindowViewModel)shell.DataContext).PageName,
            mountedViews = SectionContent.Children.OfType<System.Windows.Controls.ContentPresenter>()
                .Count(p => p.IsVisible && VisualTreeHelper.GetChildrenCount(p) > 0),
            playerVisible = PlayerPanel.IsVisible, playlistVisible = Playlist.IsVisible,
            panelWidth = PlayerPanel.ActualWidth, panelHeight = PlayerPanel.ActualHeight,
            comparison = SectionContent.Content is YouTubeViewModel yt ? new
            {
                yt.IsBusy, library = yt.Library.Items.Length, remote = yt.Songs.Items.Length, ready = yt.Songs.IsLoaded,
                missing = yt.MissingCount, review = yt.ReviewCount, found = yt.FoundCount, selected = yt.SelectedCount,
                visible = yt.DisplaySongs.Visible.Count(), covers = yt.Library.Items.Count(row => row.Cover != null),
                scope = yt.Scope.ToString(), yt.CanFind, yt.CanSort, yt.CanAdd
            } : null,
            songState = SectionContent.Content switch
            {
                YouTubeViewModel youtube => youtube.DisplaySongs.Message,
                _ => ""
            },
            songs = SectionContent.Content switch
            {
                YouTubeViewModel youtube => youtube.DisplaySongs.Items.Length,
                _ => 0
            },
            appearance = shell.Look.ToString(), pid = Environment.ProcessId, windowState = Window.GetWindow(this)?.WindowState.ToString(), vm.Page, vm.PageCount, vm.Volume, sources = _sources.Count, duration = vm.Selected?.Track.Seconds, audio = _localPlayer != null ? _localPlaying : Browser?.CoreWebView2?.IsDocumentPlayingAudio, vm.Mode, vm.NewestFirst, count = vm.Rows.Count,
            thumbnails = vm.VisibleRows.Count(r => r.Thumbnail != null),
            cover = _coverWidth, displayedCover = (CoverImage.Source as BitmapSource)?.PixelWidth, saved = vm.Rows.Count(r => r.LocalPath != null),
            position = Timeline.Value, length = Timeline.Maximum, canSeek = Timeline.IsEnabled,
            shell.ActualWidth, shell.ActualHeight,
            visible = vm.VisibleRows.Count(), first = vm.VisibleRows.FirstOrDefault()?.Number,
            selected = vm.Selected == null ? 0 : vm.Rows.IndexOf(vm.Selected) + 1,
            localNumber = vm.LocalSong?.Number, queue = _localQueue.Length,
            track = vm.LocalSong?.Title ?? vm.Selected?.Label, vm.Summary, vm.Status, vk
        };
    }

    internal static T? FindChild<T>(DependencyObject root) where T : FrameworkElement
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T view) return view;
            if (FindChild<T>(child) is { } nested) return nested;
        }
        return null;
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

    private static object PreviewSongs(bool sync = false, bool empty = false)
    {
        var songs = new SongCollection("")
        {
            Items = Enumerable.Range(1, 14).Select(i => new SongItem(i, $"Композиция {i}",
                $"Исполнитель {i}", "3:15", null)).ToArray()
        };
        if (empty)
        {
            songs.Items = [];
            songs.LoadedEmpty = true;
        }
        songs.IsLoaded = true;
        var display = new SongCollection("Плейлист пока пуст")
        {
            Items = songs.Items.Select(item => item with
            {
                LocalPath = "preview.mp3", VideoId = "preview1234",
                RemoteTitle = item.Title, RemoteArtist = item.Artist + " - Topic",
                InPlaylist = item.Number % 3 == 1, Review = item.Number % 3 == 2,
                PlaylistStatus = item.Number % 3 == 1 ? "В плейлисте" : item.Number % 3 == 2 ? "Проверить" : "Найдено",
                Candidate = item.Number % 3 == 1 ? null : new Artwork.Core.Models.YouTubeCandidateItem
                    { RemoteUri = "preview", IsSelected = item.Number % 3 == 0 }
            }).ToArray()
        };
        var playlist = new Artwork.Core.Models.PlaylistOption("preview", "Russian Indie 2026");
        return new
        {
            Songs = songs, MusicFolder = @"D:\Music\Various Artists\Russian Indie 2026", FolderStatus = "Доступна", FolderAvailable = true,
            DisplaySongs = display, Library = songs, MissingCount = 9, ReviewCount = 5, FoundCount = 9,
            SelectedCount = 4, CanSelectVisible = true, VisibleSelection = (bool?)null, CanChoosePlaylist = true, CanSort = true, CanFind = true, CanAdd = true, CanEdit = true,
            Scope = empty ? PlaylistView.Playlist : PlaylistView.Library, PlaylistNotice = (string?)null,
            Playlists = new[] { playlist }, IsBusy = false
        };
    }

    private sealed class PreviewSettings(bool editing) : Artwork.Core.Configuration.AppSettings
    {
        public bool EditingFolder => editing;
        public bool EditingMp3 => editing;
        public bool EditingYouTube => editing;
        public string ScanStatus => "";
    }

    private object LayoutPreview(string page)
    {
        FrameworkElement view = page switch
        {
            "connection" => PreviewConnection(),
            "settings" or "settings-edit" => new SettingsView(),
            "sync" => new LibraryView { DataContext = PreviewSongs(true) },
            "empty" => new LibraryView { DataContext = PreviewSongs(empty: true) },
            "library" or "youtube" => new LibraryView { DataContext = PreviewSongs() },
            _ => PreviewDialog()
        };
        if (view is SettingsView settings)
        {
            settings.DataContext = new PreviewSettings(page == "settings-edit")
            {
                MusicFolder = @"D:\Music\Indie", YouTubeClientId = "example.apps.googleusercontent.com",
                YouTubeClientSecret = "sample", YouTubeRefreshToken = "sample", JpegQuality = 70
            };
            settings.SaveButton.IsEnabled = false;
            settings.Connections.Content = PreviewConnection();
        }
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
        if (view is LibraryView preview)
        {
            preview.Picker.SelectedIndex = 0;
            root.UpdateLayout();
        }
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
          const pause = [...document.querySelectorAll('button,[role=button]')].find(e=>/^(Приостановить|Пауза|Pause)$/.test(e.innerText));
          if (pause) pause.click();
          else window.artworkPause?.();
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
