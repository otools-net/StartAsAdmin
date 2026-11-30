namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Choices made in the uninstall dialog.</summary>
/// <param name="RestoreStartupEntries">Turn the startup entries StartAsAdmin took over back on.</param>
/// <param name="DeleteData">Also delete the task list, launch history and stored passwords.</param>
public sealed record UninstallOptions(bool RestoreStartupEntries, bool DeleteData);
