namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Modal questions and messages.</summary>
public interface IDialogService
{
    /// <summary>Asks a yes/no question. Returns true when the user confirmed.</summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText);

    Task ShowErrorAsync(string title, string message);
}
