using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Localization;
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
            CloseButtonText = Strings.Common_Cancel,
        };
        return await box.ShowDialogAsync() == MessageBoxResult.Primary;
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        var box = new MessageBox { Title = title, Content = message, CloseButtonText = Strings.Common_Ok };
        await box.ShowDialogAsync();
    }

    public async Task<UninstallOptions?> AskUninstallOptionsAsync(int importedEntryCount)
    {
        var restore = new System.Windows.Controls.CheckBox
        {
            Content = PluralText.Format(Strings.Uninstall_RestoreEntries, importedEntryCount),
            IsChecked = true,
            Margin = new System.Windows.Thickness(0, 12, 0, 0),
            Visibility = importedEntryCount > 0 ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed,
        };
        var deleteData = new System.Windows.Controls.CheckBox
        {
            Content = Strings.Uninstall_DeleteData,
            IsChecked = false,
            Margin = new System.Windows.Thickness(0, 8, 0, 0),
        };
        var content = new System.Windows.Controls.StackPanel { MaxWidth = 460 };
        content.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = Strings.Uninstall_Intro,
            TextWrapping = System.Windows.TextWrapping.Wrap,
        });
        content.Children.Add(restore);
        content.Children.Add(deleteData);

        var box = new MessageBox
        {
            Title = Strings.Uninstall_Title,
            Content = content,
            PrimaryButtonText = Strings.Settings_Uninstall,
            PrimaryButtonAppearance = ControlAppearance.Danger,
            CloseButtonText = Strings.Common_Cancel,
        };
        if (await box.ShowDialogAsync() != MessageBoxResult.Primary)
        {
            return null;
        }

        return new UninstallOptions(importedEntryCount > 0 && restore.IsChecked == true, deleteData.IsChecked == true);
    }
}
