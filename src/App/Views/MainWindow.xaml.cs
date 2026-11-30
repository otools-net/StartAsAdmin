using System.Windows;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.App.Views.Pages;
using Wpf.Ui;
using Wpf.Ui.Abstractions;

namespace Otools.Net.StartAsAdmin.App.Views;

/// <summary>Shell window: navigation pane, banners and snackbars.</summary>
public partial class MainWindow
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IWizardService _wizards;

    public MainWindow(
        MainWindowViewModel viewModel,
        INavigationViewPageProvider pageProvider,
        ISnackbarService snackbarService,
        IWizardService wizards)
    {
        _viewModel = viewModel;
        _wizards = wizards;
        DataContext = viewModel;
        InitializeComponent();
        RootNavigation.SetPageProviderService(pageProvider);
        snackbarService.SetSnackbarPresenter(SnackbarPresenter);
        Loaded += OnLoaded;
    }

    public void Navigate(Type pageType) => RootNavigation.Navigate(pageType);

    /// <summary>Opens the first-run wizard once the window is visible.</summary>
    public void OpenFirstRunWizard(bool resumeAfterElevation) =>
        Dispatcher.BeginInvoke(() =>
        {
            _wizards.ShowFirstRun(resumeAfterElevation);
            _viewModel.RefreshSetupState();
            Navigate(typeof(DashboardPage));
        });

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _viewModel.RefreshSetupState();
        Navigate(typeof(DashboardPage));
    }
}
