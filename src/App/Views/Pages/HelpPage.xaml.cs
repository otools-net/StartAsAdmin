using System.Windows;
using Otools.Net.StartAsAdmin.App.ViewModels;

namespace Otools.Net.StartAsAdmin.App.Views.Pages;

public partial class HelpPage
{
    public HelpPage(HelpViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    public HelpViewModel ViewModel { get; }

    private void OnLoaded(object sender, RoutedEventArgs e) => ViewModel.Load();
}
