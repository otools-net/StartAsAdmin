using System.IO.Pipes;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;

namespace Otools.Net.StartAsAdmin.Infrastructure.Ipc;

/// <summary>Finds out who is on the other end of the service pipe.</summary>
public static class PipeClientIdentityResolver
{
    private const int UnknownSession = -1;

    public static PipeClientIdentity Resolve(NamedPipeServerStream pipe)
    {
        ArgumentNullException.ThrowIfNull(pipe);
        // Impersonate the client only long enough to copy its token. Everything else happens after
        // RevertToSelf: identity work done while impersonating can leave the client's token in the
        // async context, and later Task.Run work (the launcher) then ran as the client instead of SYSTEM.
        WindowsIdentity? identity = null;
        pipe.RunAsClient(() => identity = WindowsIdentity.GetCurrent(ifImpersonating: true));

        using (identity)
        {
            // A UAC-filtered token has Administrators as deny-only, so IsInRole(Administrator) is true
            // only for an elevated administrator.
            return new PipeClientIdentity(
                identity?.Name ?? "unknown",
                identity is not null && new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator),
                GetClientSession(pipe));
        }
    }

    private static int GetClientSession(NamedPipeServerStream pipe) =>
        NativeMethods.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var processId)
        && NativeMethods.ProcessIdToSessionId(processId, out var sessionId)
            ? (int)sessionId
            : UnknownSession;
}
