using System.Windows.Controls;
using System.Windows;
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

    public SettingsView() => InitializeComponent();
}
