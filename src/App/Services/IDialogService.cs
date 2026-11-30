namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Modal questions and messages.</summary>
public interface IDialogService
{
    /// <summary>Asks a yes/no question. Returns true when the user confirmed.</summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText);

    Task ShowErrorAsync(string title, string message);

    /// <summary>
    /// Asks whether to uninstall the service and what to clean up. Returns null when cancelled.
    /// </summary>
    /// <param name="importedEntryCount">Startup entries StartAsAdmin turned off (0 hides that choice).</param>
    Task<UninstallOptions?> AskUninstallOptionsAsync(int importedEntryCount);
}
