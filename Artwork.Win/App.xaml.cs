using System.Text.Json;
using System.Windows;
using Artwork.Core.Services;
using Artwork.Services;
using Artwork.Win.Services;
using Artwork.Win.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Artwork.Win;

public partial class App : Application
{
    private ServiceProvider? _services;
    private readonly Task<SettingsStore> _settings = Task.Run(() =>
    {
        var store = new SettingsStore(new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            WriteIndented = true
        });
        store.Load();
        return store;
    });

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling = true)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    protected override async void OnStartup(StartupEventArgs e)
    {
        SetCurrentProcessExplicitAppUserModelID("Artwork.Motherland.Desktop");
        base.OnStartup(e);

        SettingsStore settingsStore;
        try { settingsStore = await _settings; }
        catch (Exception)
        {
            MessageBox.Show("Не удалось прочитать настройки Artwork. Проверь доступ к файлу и профиль Windows.", "Artwork");
            Shutdown(1);
            return;
        }

        var settings = settingsStore.Current;
        var snapshot = e.Args.Contains("--motherland") ? MotherlandViewModel.ReadSnapshotAsync(settings.MusicFolder) : null;
        var registrations = new ServiceCollection();
        registrations.AddSingleton(settingsStore);
        registrations.AddSingleton<ISettingsStore>(settingsStore);
        registrations.AddSingleton(settings);
        registrations.AddHttpClient();
        registrations.AddSingleton<IDialogService, DialogService>();
        registrations.AddSingleton<IArtworkLookupService, ArtworkLookupService>();
        registrations.AddSingleton<IArtworkService, ArtworkService>();
        registrations.AddSingleton<IScanWorkflowService, ScanWorkflowService>();
        registrations.AddSingleton<IYouTubeWorkflowService, YouTubeWorkflowService>();
        registrations.AddSingleton<ScanViewModel>();
        registrations.AddSingleton<YouTubeViewModel>();
        registrations.AddSingleton<SettingsViewModel>();
        registrations.AddSingleton<MainWindowViewModel>();
        registrations.AddSingleton<MainWindow>();

        _services = registrations.BuildServiceProvider();
        var mainWindow = _services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        var signIn = e.Args.Contains("--youtube-login");
        if (signIn)
            _services.GetRequiredService<MainWindowViewModel>().ShowSettingsCommand.Execute(null);
        else if (e.Args.Contains("--motherland"))
            _services.GetRequiredService<MainWindowViewModel>().ShowMotherlandCommand.Execute(null);
        else
            _services.GetRequiredService<MainWindowViewModel>().ShowLibraryCommand.Execute(null);
        if (snapshot?.IsCompletedSuccessfully == true)
            _services.GetRequiredService<MainWindowViewModel>().Motherland.Open(snapshot.Result);
        mainWindow.Show();
        if (signIn)
            _services.GetRequiredService<SettingsViewModel>().AuthorizeYouTubeCommand.Execute(null);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
