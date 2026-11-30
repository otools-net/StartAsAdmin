using Wpf.Ui;
using Wpf.Ui.Controls;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Shows notifications in the main window's snackbar presenter.</summary>
public sealed class SnackbarNotificationService(ISnackbarService snackbarService) : INotificationService
{
    private static readonly TimeSpan _successDuration = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan _errorDuration = TimeSpan.FromSeconds(8);

    public void ShowSuccess(string title, string message) =>
        snackbarService.Show(title, message, ControlAppearance.Success, new SymbolIcon(SymbolRegular.CheckmarkCircle24), _successDuration);

    public void ShowError(string title, string message) =>
        snackbarService.Show(title, message, ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircle24), _errorDuration);
}
