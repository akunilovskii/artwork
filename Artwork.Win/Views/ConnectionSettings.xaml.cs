using System.Windows;
using System.Windows.Controls;
using Artwork.Core.Services;

namespace Artwork.Win.Views;

public partial class ConnectionSettings : UserControl
{
    public ConnectionSettings() => InitializeComponent();

    private void InputChanged(object sender, RoutedEventArgs e)
    {
        using var input = SourceCode.SecurePassword;
        bool empty = input.Length == 0;
        Hint.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        LoadButton.IsEnabled = !empty;
        if (!empty)
        {
            Servers.ItemsSource = null;
            Message.Text = "";
        }
    }

    private async void LoadServers(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        Servers.ItemsSource = null;
        Message.Text = "Загружаем серверы…";
        try
        {
            var loading = PlayerSubscription.LoadAsync(SourceCode.Password);
            SourceCode.Clear();
            var servers = await loading;
            if (!IsLoaded) return;
            Servers.ItemsSource = servers;
            Servers.SelectedIndex = servers.Count == 0 ? -1 : 0;
            Message.Text = servers.Count == 0 ? "Нет доступных серверов." : $"Доступно серверов: {servers.Count}";
        }
        catch { Message.Text = "Не удалось загрузить серверы. Проверь ссылку или ключ."; }
        finally { IsEnabled = true; }
    }
}
