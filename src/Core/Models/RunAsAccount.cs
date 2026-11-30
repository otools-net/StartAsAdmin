namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>Which account a managed task runs under.</summary>
public enum RunAsAccount
{
    /// <summary>The user who just signed in.</summary>
    CurrentUser,

    /// <summary>A named account (typically the Admin account) whose password is stored by the service.</summary>
    SpecificAccount,

    /// <summary>The LocalSystem account.</summary>
    LocalSystem,
}
