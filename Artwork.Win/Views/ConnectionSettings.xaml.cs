using System.Windows;
using System.Windows.Controls;
using Artwork.Core.Services;

namespace Artwork.Win.Views;

public partial class ConnectionSettings : UserControl
{
    public ConnectionSettings() => InitializeComponent();

    private PlayerServer? _active;

    public void SetActive(PlayerServer? server)
    {
        _active = server;
        Summary.Visibility = EditButton.Visibility = server == null ? Visibility.Collapsed : Visibility.Visible;
        SetEditing(server == null);
        ActiveName.Text = server?.Name ?? "";
        ActiveAddress.Text = server?.MaskedAddress ?? "";
        AddressLabel.Text = server?.Source == null ? "Адрес сервера" :
            server.Source.StartsWith("https:", StringComparison.OrdinalIgnoreCase) ? "Подписка Happ" : "Ключ VLESS";
    }

    public void ResetEditor() => SetEditing(_active == null);

    private void ToggleEdit(object sender, RoutedEventArgs e) => SetEditing(!Editor.IsVisible);

    private void SetEditing(bool editing)
    {
        Editor.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
        EditButton.Content = editing ? "Отмена" : "Изменить";
        SourceCode.Clear();
        Servers.ItemsSource = null;
        Message.Text = "";
        UpdateInput(true);
    }

    private void UpdateInput(bool empty)
    {
        bool reuse = empty && _active?.Source != null;
        Hint.Text = reuse ? _active!.MaskedAddress : "https://…  или  vless://…";
        Hint.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        LoadButton.Content = reuse ? "Обновить" : "Загрузить";
        LoadButton.IsEnabled = reuse || !empty;
    }

    private void InputChanged(object sender, RoutedEventArgs e)
    {
        using var input = SourceCode.SecurePassword;
        bool empty = input.Length == 0;
        UpdateInput(empty);
        Servers.ItemsSource = null;
        Message.Text = "";
    }

    private async void LoadServers(object sender, RoutedEventArgs e)
    {
        using var activity = (Window.GetWindow(this)?.DataContext as Artwork.Win.ViewModels.MainWindowViewModel)?.BeginOperation("Загружаем серверы…");
        IsEnabled = false;
        Servers.ItemsSource = null;
        Message.Text = "Загружаем серверы…";
        try
        {
            var address = SourceCode.Password;
            if (address.Length == 0) address = _active?.Source ?? "";
            var servers = await PlayerSubscription.LoadAsync(address);

            if (!Editor.IsVisible) return;
            Servers.ItemsSource = servers;
            Servers.SelectedItem = servers.FirstOrDefault(item => item.Name == _active?.Name) ?? servers.FirstOrDefault();
            Message.Text = servers.Count == 0 ? "Нет доступных серверов." : $"Доступно серверов: {servers.Count}";
        }
        catch { Message.Text = "Не удалось загрузить серверы. Проверь ссылку или ключ."; }
        finally { IsEnabled = true; }
    }
}
