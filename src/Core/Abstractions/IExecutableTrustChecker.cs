using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Detects executables that a standard user could replace (privilege-escalation risk).</summary>
public interface IExecutableTrustChecker
{
    ExecutableTrustReport Check(string executablePath);
}
