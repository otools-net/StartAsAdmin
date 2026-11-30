using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>
/// Grants desktop access by starting the service exe itself as SYSTEM inside the target session with
/// the <see cref="DesktopAccessGranter.HelperVerb"/> verb. A service in session 0 cannot open another
/// session's window station directly.
/// </summary>
public sealed class SessionHelperDesktopAccess(string helperExecutablePath) : IDesktopAccessProvider
{
    private const uint HelperTimeoutMilliseconds = 15_000;
    private const uint OwnTokenAccess = TOKEN_DUPLICATE | TOKEN_QUERY | TOKEN_ASSIGN_PRIMARY | TOKEN_ADJUST_DEFAULT | TOKEN_ADJUST_SESSIONID;

    public void EnsureAccess(int sessionId, SecurityIdentifier accountSid)
    {
        ArgumentNullException.ThrowIfNull(accountSid);
        using var ownToken = TokenOperations.OpenCurrentProcessToken(OwnTokenAccess);
        using var sessionToken = TokenOperations.Duplicate(ownToken);
        TokenOperations.SetSessionId(sessionToken, sessionId);

        var commandLine = $"\"{helperExecutablePath}\" {DesktopAccessGranter.HelperVerb} {accountSid.Value}";
        using var helper = ProcessStarter.Start(sessionToken, commandLine, Path.GetDirectoryName(helperExecutablePath), IntPtr.Zero, hidden: true);
        WaitForSuccess(helper);
    }

    private static void WaitForSuccess(StartedProcess helper)
    {
        var waitResult = NativeMethods.WaitForSingleObject(helper.Handle, HelperTimeoutMilliseconds);
        if (waitResult != WAIT_OBJECT_0)
        {
            throw new InvalidOperationException("The desktop access helper did not finish in time.");
        }

        if (!NativeMethods.GetExitCodeProcess(helper.Handle, out var exitCode))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not read the helper's exit code.");
        }

        if (exitCode != 0)
        {
            throw new InvalidOperationException($"The desktop access helper failed with exit code {exitCode}.");
        }
    }
}
