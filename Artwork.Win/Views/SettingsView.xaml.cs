using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class SettingsView : UserControl
{
    private void ShowSecret(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel model) ((PasswordBox)sender).Password = model.YouTubeClientSecret;
    }

    private void EditSecret(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel model) model.YouTubeClientSecret = ((PasswordBox)sender).Password;
    }

    private void ScrollPage(object sender, MouseWheelEventArgs e)
    {
        if (Connections.Content is ConnectionSettings connection && connection.Servers.IsDropDownOpen) return;
        // Handle the wheel before text fields and collapsed selectors consume it.
        var lines = SystemParameters.WheelScrollLines;
        var distance = lines < 0 ? Scroller.ViewportHeight : lines * 16;
        Scroller.ScrollToVerticalOffset(Scroller.VerticalOffset - distance * e.Delta / Mouse.MouseWheelDeltaForOneLine);
        e.Handled = true;
    }

    internal void Reveal(string section)
    {
        var connections = Connections.Content as ConnectionSettings;
        FrameworkElement? target = section switch
        {
            "YouTube" => YouTubeSection,
            "VK" => connections?.VkSection,
            "VPN" => connections?.VpnSection,
            _ => FolderSection
        };
        if (target == null) return;
        var top = target.TranslatePoint(new Point(), Scroller).Y + Scroller.VerticalOffset;
        Scroller.ScrollToVerticalOffset(Math.Max(0, top - 6));
    }

    public SettingsView() => InitializeComponent();
}
