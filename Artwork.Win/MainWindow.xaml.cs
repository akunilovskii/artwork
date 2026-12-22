using System.Windows;
using Artwork.Win.ViewModels;

namespace Artwork.Win;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}

