using System.Windows;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.ViewModels;

namespace Otools.Net.StartAsAdmin.App.Views.Pages;

public partial class DashboardPage
{
    private readonly HelpNavigator _help;

    public DashboardPage(DashboardViewModel viewModel, HelpNavigator help)
    {
        ViewModel = viewModel;
        _help = help;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    public DashboardViewModel ViewModel { get; }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await ViewModel.LoadAsync();

    private void OnHelpClick(object sender, RoutedEventArgs e) => _help.Show("dashboard");
}
