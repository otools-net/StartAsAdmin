using Wpf.Ui.Controls;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Dialogs styled with WPF-UI's Fluent message box.</summary>
public sealed class WpfUiDialogService : IDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        var box = new MessageBox
        {
            Title = title,
            Content = message,
            PrimaryButtonText = confirmText,
            PrimaryButtonAppearance = ControlAppearance.Primary,
            CloseButtonText = "Cancel",
        };
        return await box.ShowDialogAsync() == MessageBoxResult.Primary;
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        var box = new MessageBox { Title = title, Content = message, CloseButtonText = "OK" };
        await box.ShowDialogAsync();
    }
}
