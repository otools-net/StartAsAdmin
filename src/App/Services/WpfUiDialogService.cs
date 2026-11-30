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

    public async Task<UninstallOptions?> AskUninstallOptionsAsync(int importedEntryCount)
    {
        var restore = new System.Windows.Controls.CheckBox
        {
            Content = importedEntryCount == 1
                ? "Turn the original startup entry back on (it starts with Windows again, with its usual password prompt)"
                : $"Turn the {importedEntryCount} original startup entries back on (they start with Windows again, with their usual password prompt)",
            IsChecked = true,
            Margin = new System.Windows.Thickness(0, 12, 0, 0),
            Visibility = importedEntryCount > 0 ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed,
        };
        var deleteData = new System.Windows.Controls.CheckBox
        {
            Content = "Also delete the task list, launch history and saved passwords",
            IsChecked = false,
            Margin = new System.Windows.Thickness(0, 8, 0, 0),
        };
        var content = new System.Windows.Controls.StackPanel { MaxWidth = 460 };
        content.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = "The service is removed together with its Task Scheduler tasks, the Start menu shortcut and the program files. " +
                   "Managed tasks will no longer start at logon.",
            TextWrapping = System.Windows.TextWrapping.Wrap,
        });
        content.Children.Add(restore);
        content.Children.Add(deleteData);

        var box = new MessageBox
        {
            Title = "Uninstall StartAsAdmin?",
            Content = content,
            PrimaryButtonText = "Uninstall",
            PrimaryButtonAppearance = ControlAppearance.Danger,
            CloseButtonText = "Cancel",
        };
        if (await box.ShowDialogAsync() != MessageBoxResult.Primary)
        {
            return null;
        }

        return new UninstallOptions(importedEntryCount > 0 && restore.IsChecked == true, deleteData.IsChecked == true);
    }
}
