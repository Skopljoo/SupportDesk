using Avalonia.Controls;
using TicketSistemApp.ViewModels;

namespace TicketSistemApp;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
