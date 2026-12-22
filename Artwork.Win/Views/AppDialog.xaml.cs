using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Artwork.Win.Views;

public partial class AppDialog : Window
{
    public AppDialog(string title, string message, bool showCancel)
    {
        InitializeComponent();
        DataContext = new AppDialogViewModel(title, message, showCancel, CloseWithResult);
    }

    private void CloseWithResult(bool result)
    {
        DialogResult = result;
    }

    private sealed partial class AppDialogViewModel(
        string title,
        string message,
        bool showCancel,
        Action<bool> close) : ObservableObject
    {
        public string Title { get; } = title;
        public string Message { get; } = message;
        public bool ShowCancel { get; } = showCancel;

        [RelayCommand]
        private void Confirm() => close(true);

        [RelayCommand]
        private void Cancel() => close(false);
    }
}
