using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>Readable wrappers around the token APIs. Every failure throws <see cref="Win32Exception"/>.</summary>
internal static class TokenOperations
{
    /// <summary>Logs the account on (interactive logon) and returns its token (filtered if UAC applies).</summary>
    public static SafeTokenHandle LogonAccount(AccountName account, string password)
    {
        if (!NativeMethods.LogonUser(account.User, account.Domain, password, LOGON32_LOGON_INTERACTIVE, LOGON32_PROVIDER_DEFAULT, out var token))
        {
            var error = Marshal.GetLastPInvokeError();
            token.Dispose();
            throw new Win32Exception(error, UiText.Format(InfrastructureStrings.Launch_CredentialsRejected, account, new Win32Exception(error).Message));
        }

        return token;
    }

    /// <summary>The token of the user signed in to <paramref name="sessionId"/> (requires SeTcbPrivilege).</summary>
    public static SafeTokenHandle QuerySessionUserToken(int sessionId)
    {
        if (!NativeMethods.WTSQueryUserToken((uint)sessionId, out var token))
        {
            var error = Marshal.GetLastPInvokeError();
            token.Dispose();
            throw new Win32Exception(error, $"Could not get the token of the user in session {sessionId}.");
        }

        return token;
    }

    /// <summary>The token of the current process (SYSTEM when running as the service).</summary>
    public static SafeTokenHandle OpenCurrentProcessToken(uint access)
    {
        if (!NativeMethods.OpenProcessToken(NativeMethods.GetCurrentProcess(), access, out var token))
        {
            var error = Marshal.GetLastPInvokeError();
            token.Dispose();
            throw new Win32Exception(error, "Could not open the service's own token.");
        }

        return token;
    }

    /// <summary>
    /// Returns the full (elevated) token. For a UAC-filtered admin token this is the linked token; a
    /// caller with SeTcbPrivilege receives it as a primary token that can start processes.
    /// </summary>
    public static SafeTokenHandle GetElevatedToken(SafeTokenHandle token, string accountDescription)
    {
        var elevationType = GetInt32(token, TokenElevationType);
        if (elevationType != TokenElevationTypeLimited)
        {
            // Default = UAC off or built-in Administrator; Full = already elevated.
            return Duplicate(token);
        }

        if (!NativeMethods.GetTokenInformationHandle(token, TokenLinkedToken, out var linked, IntPtr.Size, out _))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not get the elevated token of {accountDescription}.");
        }

        return new SafeTokenHandle(linked);
    }

    /// <summary>True when the token belongs to a member of Administrators (filtered or not).</summary>
    public static bool CanElevate(SafeTokenHandle token)
    {
        if (GetInt32(token, TokenElevationType) is TokenElevationTypeLimited or TokenElevationTypeFull)
        {
            return true;
        }

        using var identity = CreateIdentity(token);
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>SID of the account that owns the token.</summary>
    public static SecurityIdentifier GetUserSid(SafeTokenHandle token)
    {
        using var identity = CreateIdentity(token);
        return identity.User ?? throw new InvalidOperationException("The token has no user SID.");
    }

    /// <summary>The logon SID (S-1-5-5-x-y) of the token's logon session; objects of a session are often shared only with it.</summary>
    public static SecurityIdentifier GetLogonSid(SafeTokenHandle token)
    {
        _ = NativeMethods.GetTokenInformationBuffer(token, TokenLogonSid, IntPtr.Zero, 0, out var length);
        if (length == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not read the logon SID of the token.");
        }

        var buffer = Marshal.AllocHGlobal(length);
        try
        {
            if (!NativeMethods.GetTokenInformationBuffer(token, TokenLogonSid, buffer, length, out _))
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not read the logon SID of the token.");
            }

            var groups = Marshal.PtrToStructure<TOKEN_GROUPS_SINGLE>(buffer);
            if (groups.GroupCount < 1)
            {
                throw new InvalidOperationException("The token has no logon SID.");
            }

            return new SecurityIdentifier(groups.Sid);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [SuppressMessage("Reliability", "S3869", Justification = "WindowsIdentity only accepts a raw token handle; it duplicates the handle, and the SafeHandle stays alive for the whole call.")]
    private static WindowsIdentity CreateIdentity(SafeTokenHandle token) => new(token.DangerousGetHandle());

    /// <summary>Creates a primary token copy that can be modified and used with CreateProcessAsUser.</summary>
    public static SafeTokenHandle Duplicate(SafeTokenHandle token)
    {
        if (!NativeMethods.DuplicateTokenEx(token, MAXIMUM_ALLOWED, IntPtr.Zero, SecurityImpersonation, TokenPrimary, out var duplicate))
        {
            var error = Marshal.GetLastPInvokeError();
            duplicate.Dispose();
            throw new Win32Exception(error, "Could not duplicate the token.");
        }

        return duplicate;
    }

    /// <summary>Moves the token to another session so the process appears on that user's desktop.</summary>
    public static void SetSessionId(SafeTokenHandle token, int sessionId)
    {
        var value = sessionId;
        if (!NativeMethods.SetTokenInformation(token, TokenSessionId, ref value, sizeof(int)))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not assign the token to session {sessionId}.");
        }
    }

    /// <summary>Enables a privilege the process token already holds (e.g. SeBackupPrivilege).</summary>
    public static void EnablePrivilege(string privilegeName)
    {
        using var token = OpenCurrentProcessToken(TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY);
        if (!NativeMethods.LookupPrivilegeValue(null, privilegeName, out var luid))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Unknown privilege {privilegeName}.");
        }

        var privileges = new TOKEN_PRIVILEGES_SINGLE { PrivilegeCount = 1, Luid = luid, Attributes = SE_PRIVILEGE_ENABLED };
        if (!NativeMethods.AdjustTokenPrivileges(token, false, ref privileges, 0, IntPtr.Zero, IntPtr.Zero))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not enable {privilegeName}.");
        }
    }

    private static int GetInt32(SafeTokenHandle token, int informationClass)
    {
        if (!NativeMethods.GetTokenInformationInt32(token, informationClass, out var value, sizeof(int), out _))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not read token information.");
        }

        return value;
    }
}
