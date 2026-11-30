using System.Security.Principal;

namespace Otools.Net.StartAsAdmin.Infrastructure.Security;

/// <summary>Facts about the identity of the running process.</summary>
public static class CurrentProcessSecurity
{
    /// <summary>
    /// True when the process runs with a full administrator token. A UAC-filtered token has the
    /// Administrators group as deny-only, so <see cref="WindowsPrincipal.IsInRole(WindowsBuiltInRole)"/> is false.
    /// </summary>
    public static bool IsElevatedAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>SID of the account running this process.</summary>
    public static string CurrentUserSid()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User?.Value ?? throw new InvalidOperationException("The current process has no user SID.");
    }

    /// <summary>True when running as LocalSystem.</summary>
    public static bool IsLocalSystem()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.IsSystem;
    }
}
