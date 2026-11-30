using System.Security.AccessControl;
using System.Security.Principal;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>An allow/deny entry on a window station or desktop.</summary>
internal sealed class WindowObjectAccessRule(IdentityReference identity, int accessMask, AccessControlType type)
    : AccessRule(identity, accessMask, false, InheritanceFlags.None, PropagationFlags.None, type);
