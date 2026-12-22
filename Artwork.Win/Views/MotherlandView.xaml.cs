using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Artwork.Core.Models;
using Artwork.Core.Services;
using Microsoft.Web.WebView2.Wpf;
using Artwork.Win.ViewModels;
using Microsoft.Web.WebView2.Core;

namespace Artwork.Win.Views;

public partial class MotherlandView : UserControl
{
    private const string Url = "https://vk.ru/audios-34035188";
    private MotherlandViewModel Model => (MotherlandViewModel)DataContext;
    private static readonly string Script = ReadScript();

    public MotherlandView() => InitializeComponent();

    private static string ReadScript()
    {
        using var stream = typeof(MotherlandView).Assembly.GetManifestResourceStream("Artwork.Win.Services.Motherland.js");
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd();
    }

    private async void Open(object sender, RoutedEventArgs e)
    {
        var model = Model;
        Application.Current.Exit += OnExit;
        model.Open();
        model.Play = Play;

        await SwitchAsync(null);
    }

    private WebView2 Browser = null!;
    private bool _stopped;
    private PlayerProxy? _proxy;

    private async void LoadServers(object sender, RoutedEventArgs e)
    {
        var model = Model;
        LoadButton.IsEnabled = false;
        Servers.ItemsSource = null;
        try
        {
            var loading = PlayerSubscription.LoadAsync(SourceCode.Password);
            SourceCode.Clear();
            var servers = await loading;
            if (!IsLoaded) return;
            Servers.ItemsSource = servers;
            Servers.SelectedIndex = servers.Count == 0 ? -1 : 0;
            model.Status = servers.Count == 0 ? "No supported servers. Paste a direct VLESS link." :
                $"Loaded {servers.Count} servers. Select a location and click Connect VK.";
        }
        catch { model.Status = "Could not read subscription. Try an HTTPS subscription or a direct VLESS link."; }
        finally { LoadButton.IsEnabled = true; }
    }

    private async void Connect(object sender, RoutedEventArgs e)
    {
        if (Servers.SelectedItem is PlayerServer server) await SwitchAsync(server);
        else Model.Status = "Paste your link in the masked field and choose Load VLESS first.";
    }

    private async void Direct(object sender, RoutedEventArgs e) => await SwitchAsync(null);

    private async Task SwitchAsync(PlayerServer? server)
    {
        var model = Model;
        ConnectButton.IsEnabled = DirectButton.IsEnabled = false;
        try
        {
            var proxy = server == null ? null : await server.ConnectAsync();
            if (!IsLoaded || _stopped) { proxy?.Dispose(); return; }
            StopPlayer();
            _proxy = proxy;
            Connection.Text = "Opening VK...";
            Browser = new WebView2();
            Host.Children.Add(Browser);
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Artwork", proxy == null ? "VKProfile" : "VKProxyProfile");
            var flags = proxy == null ? "--no-proxy-server" : $"--proxy-server=http://127.0.0.1:{proxy.Port} --disable-quic";
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: folder,
                options: new CoreWebView2EnvironmentOptions(flags));
            if (!IsLoaded) return;
            await Browser.EnsureCoreWebView2Async(environment);
            if (!IsLoaded) return;
            Connection.Text = server == null ? "Direct" : "Xray / " + server.Name;
            model.Status = "Sign in to VK below, then import loaded tracks. Double-click a track to replay.";
            Browser.CoreWebView2.NavigationCompleted += (_, result) =>
            {
                if (!result.IsSuccess && IsLoaded)
                    model.Status = $"VK navigation failed ({result.WebErrorStatus}). Check the selected server or choose Direct.";
            };
            Browser.CoreWebView2.Navigate(Url);
        }
        catch
        {
            if (Connection.Text == "Opening VK...") { StopPlayer(); Connection.Text = "Offline"; }
            model.Status = "Could not start player. Check WebView2 and the selected Happ server.";
        }
        finally { ConnectButton.IsEnabled = DirectButton.IsEnabled = true; }
    }

    private void StopPlayer()
    {
        Host.Children.Clear();
        Browser?.Dispose();
        _proxy?.Dispose();
        _proxy = null;
    }

    private void OnExit(object sender, ExitEventArgs e)
    {
        _stopped = true;
        StopPlayer();
    }

    private void Close(object sender, RoutedEventArgs e)
    {
        if (Application.Current != null) Application.Current.Exit -= OnExit;
        if (DataContext is MotherlandViewModel model) model.Play = null;
        StopPlayer();
    }

    private void Navigate(object sender, RoutedEventArgs e) => Browser?.CoreWebView2?.Navigate(Url);

    private async void Import(object sender, RoutedEventArgs e)
    {
        var model = Model;
        try
        {
            var json = await Browser.ExecuteScriptAsync(Script + "(null)");
            var batch = JsonSerializer.Deserialize<MotherlandBatch>(json);
            if (batch == null) model.Status = "Open Motherland and choose Default or Date added in VK.";
            else model.Import(batch);
        }
        catch (Exception ex) { model.Status = ex.Message; }
    }

    private async void Listen(object sender, RoutedEventArgs e)
    {
        if (Model.Selected != null) await Play(Model.Selected.Id);
    }

    private async Task Play(string id)
    {
        var model = Model;
        try
        {
            if (id.Length == 0) { model.Status = "Unavailable in VK. Reimport after reconnecting."; return; }
            var result = await Browser.ExecuteScriptAsync(Script + "(" + JsonSerializer.Serialize(id) + ")");
            model.Status = result == "true" ? "Playback requested in VK. Check the VK player below." :
                "Track not loaded. Sign in, scroll to the track in VK and retry.";
        }
        catch (Exception ex) { model.Status = ex.Message; }
    }

    private void Reveal(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox { SelectedItem: not null } list) list.ScrollIntoView(list.SelectedItem);
    }
}
