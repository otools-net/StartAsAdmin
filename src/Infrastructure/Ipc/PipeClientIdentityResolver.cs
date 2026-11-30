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
        var userName = "unknown";
        var isElevatedAdministrator = false;

        // Impersonate the client briefly: a UAC-filtered token has Administrators as deny-only, so
        // IsInRole(Administrator) is true only for an elevated administrator.
        pipe.RunAsClient(() =>
        {
            using var identity = WindowsIdentity.GetCurrent(ifImpersonating: true);
            if (identity is not null)
            {
                userName = identity.Name;
                isElevatedAdministrator = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
        });

        return new PipeClientIdentity(userName, isElevatedAdministrator, GetClientSession(pipe));
    }

    private static int GetClientSession(NamedPipeServerStream pipe) =>
        NativeMethods.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var processId)
        && NativeMethods.ProcessIdToSessionId(processId, out var sessionId)
            ? (int)sessionId
            : UnknownSession;
}
