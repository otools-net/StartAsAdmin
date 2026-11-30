using System.Security.Principal;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>Makes sure an account may use the interactive desktop of a session.</summary>
public interface IDesktopAccessProvider
{
    void EnsureAccess(int sessionId, SecurityIdentifier accountSid);
}
