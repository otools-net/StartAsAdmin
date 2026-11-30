using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>Information about interactive (console) sessions.</summary>
public static class InteractiveSessions
{
    /// <summary>
    /// Returns the console session when a user is signed in to it. Needs SeTcbPrivilege (LocalSystem)
    /// to confirm the user; returns false otherwise.
    /// </summary>
    public static bool TryGetSignedInConsoleSession(out int sessionId)
    {
        var console = NativeMethods.WTSGetActiveConsoleSessionId();
        sessionId = (int)console;
        if (console == INVALID_SESSION_ID)
        {
            return false;
        }

        var hasUser = NativeMethods.WTSQueryUserToken(console, out var token);
        token.Dispose();
        return hasUser;
    }
}
