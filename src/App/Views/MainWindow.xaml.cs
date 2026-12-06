using System.ComponentModel;
using System.Windows;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.App.Views.Pages;
using Wpf.Ui;
using Wpf.Ui.Abstractions;

namespace Otools.Net.StartAsAdmin.App.Views;

/// <summary>Shell window: navigation pane, banners, snackbars, and hiding in the notification area.</summary>
public partial class MainWindow
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IWizardService _wizards;
    private readonly TrayBehavior _tray;

    /// <summary>Normal or maximized: the state to come back to from the notification area.</summary>
    private WindowState _restoreState = WindowState.Normal;

    public MainWindow(
        MainWindowViewModel viewModel,
        INavigationViewPageProvider pageProvider,
        ISnackbarService snackbarService,
        IWizardService wizards,
        TrayBehavior tray)
    {
        _viewModel = viewModel;
        _wizards = wizards;
        _tray = tray;
        DataContext = viewModel;
        InitializeComponent();
        RootNavigation.SetPageProviderService(pageProvider);
        snackbarService.SetSnackbarPresenter(SnackbarPresenter);
        Loaded += OnLoaded;
        StateChanged += OnStateChanged;
        Closing += OnClosing;
        Closed += (_, _) => _tray.LeaveTray();
        _tray.OpenRequested += (_, _) => RestoreFromTray();
        _tray.ExitRequested += (_, _) => ExitFromTray();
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

    /// <summary>Another start of the app asked for this window: show it, also from the notification area.</summary>
    public void BringToFront()
    {
        if (_tray.IsInTray || !IsVisible)
        {
            RestoreFromTray();
            return;
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = _restoreState;
        }

        Activate();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _viewModel.RefreshSetupState();
        Navigate(typeof(DashboardPage));
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState != WindowState.Minimized)
        {
            _restoreState = WindowState;
            return;
        }

        if (_tray.ShouldHideOnMinimize())
        {
            Hide();
            _tray.EnterTray(closed: false);
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (AppLifetime.IsExiting || !_tray.ShouldHideOnClose())
        {
            return;
        }

        e.Cancel = true;
        Hide();
        _tray.EnterTray(closed: true);
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = _restoreState;
        Activate();
        _tray.LeaveTray();
    }

    private void ExitFromTray()
    {
        _tray.RequestExit();
        Close();
    }
}
