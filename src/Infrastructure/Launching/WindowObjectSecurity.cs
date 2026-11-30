using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>Managed access to the DACL of a window station or desktop.</summary>
internal sealed class WindowObjectSecurity : NativeObjectSecurity
{
    public WindowObjectSecurity(SafeHandle handle)
        : base(false, ResourceType.WindowObject, handle, AccessControlSections.Access)
    {
    }

    public override Type AccessRightType => typeof(int);

    public override Type AccessRuleType => typeof(WindowObjectAccessRule);

    public override Type AuditRuleType => typeof(AuditRule);

    public void AllowAccess(SecurityIdentifier sid, int accessMask) =>
        AddAccessRule(new WindowObjectAccessRule(sid, accessMask, AccessControlType.Allow));

    public void Save(SafeHandle handle) => Persist(handle, AccessControlSections.Access);

    public override AccessRule AccessRuleFactory(
        IdentityReference identityReference,
        int accessMask,
        bool isInherited,
        InheritanceFlags inheritanceFlags,
        PropagationFlags propagationFlags,
        AccessControlType type) =>
        new WindowObjectAccessRule(identityReference, accessMask, type);

    public override AuditRule AuditRuleFactory(
        IdentityReference identityReference,
        int accessMask,
        bool isInherited,
        InheritanceFlags inheritanceFlags,
        PropagationFlags propagationFlags,
        AuditFlags flags) =>
        throw new NotSupportedException("Auditing window objects is not needed.");
}
