using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using Artwork.Win.ViewModels;

namespace Artwork.Win.Views;

public partial class SettingsView : UserControl
{
    private void ArrangeFields(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged && sender is System.Windows.Controls.Primitives.UniformGrid grid)
            grid.Columns = e.NewSize.Width >= 520 ? 2 : 1;
    }

    private void ArrangeActions(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged || sender is not DockPanel panel) return;
        var actions = (StackPanel)panel.Children[0];
        var narrow = e.NewSize.Width < 535;
        DockPanel.SetDock(actions, narrow ? Dock.Bottom : Dock.Right);
        actions.Margin = new Thickness(0, narrow ? 10 : 0, 0, 0);
    }

    private void ShowSecret(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (DataContext is SettingsViewModel model)
            ((PasswordBox)sender).Password = (bool)e.NewValue ? model.YouTubeClientSecret : "";
    }

    private void EditSecret(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox { IsVisible: true } input && DataContext is SettingsViewModel model)
            model.YouTubeClientSecret = input.Password;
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
