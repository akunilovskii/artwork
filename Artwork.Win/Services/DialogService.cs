using System.IO;
using System.Windows;
using Artwork.Win.Views;
using Microsoft.Win32;

namespace Artwork.Win.Services;

public interface IDialogService
{
    event EventHandler<string>? NotificationRequested;
    bool ShowMessage(string title, string message, bool showCancel = false);
    string? SelectFolder(string title, string? initialFolder = null);
    void Notify(string message);
}

public sealed class DialogService : IDialogService
{
    public event EventHandler<string>? NotificationRequested;

    public bool ShowMessage(string title, string message, bool showCancel = false)
    {
        var dialog = new AppDialog(title, message, showCancel)
        {
            Owner = Application.Current?.MainWindow
        };
        return dialog.ShowDialog() == true;
    }

    public string? SelectFolder(string title, string? initialFolder = null)
    {
        var dialog = new OpenFolderDialog
        {
            Title = title,
            InitialDirectory = Directory.Exists(initialFolder) ? initialFolder : null
        };
        return dialog.ShowDialog(Application.Current?.MainWindow) == true ? dialog.FolderName : null;
    }

    public void Notify(string message) => NotificationRequested?.Invoke(this, message);
}
