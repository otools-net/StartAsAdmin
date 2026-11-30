using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Otools.Net.StartAsAdmin.Infrastructure.Ipc;

/// <summary>ACL of the service pipe. See agents/decisions/ADR-003-ipc.md.</summary>
public static class PipeSecurityFactory
{
    /// <summary>Rights local users get: talk to the service and read the pipe's owner, never create server instances.</summary>
    public const PipeAccessRights ClientRights = PipeAccessRights.ReadWrite | PipeAccessRights.ReadPermissions;

    public static PipeSecurity Create()
    {
        var security = new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(Sid(WellKnownSidType.NetworkSid), PipeAccessRights.FullControl, AccessControlType.Deny));
        security.AddAccessRule(new PipeAccessRule(Sid(WellKnownSidType.LocalSystemSid), PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(Sid(WellKnownSidType.BuiltinAdministratorsSid), PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(Sid(WellKnownSidType.AuthenticatedUserSid), ClientRights, AccessControlType.Allow));
        return security;
    }

    /// <summary>
    /// True when the pipe was created by SYSTEM or an administrator. The app checks this before sending
    /// anything, so a standard user cannot impersonate the service by creating the pipe first.
    /// </summary>
    public static bool IsTrustedServerOwner(SecurityIdentifier? owner) =>
        owner is not null
        && (owner.IsWellKnown(WellKnownSidType.LocalSystemSid) || owner.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid));

    private static SecurityIdentifier Sid(WellKnownSidType type) => new(type, null);
}
