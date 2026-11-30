using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Parsing;

namespace Otools.Net.StartAsAdmin.Core.ManagedTasks;

/// <summary>Creates managed tasks with sensible defaults.</summary>
public static class ManagedTaskFactory
{
    /// <summary>Default delay after logon: start right away. Users can add a delay per task.</summary>
    public static readonly TimeSpan DefaultDelay = TimeSpan.Zero;

    /// <summary>
    /// Converts an existing startup entry into a task that runs elevated as <paramref name="adminAccount"/>
    /// through the service (visible on the desktop, no UAC dialog).
    /// </summary>
    public static ManagedTask FromStartupEntry(StartupEntry entry, string adminAccount, TimeSpan delay)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrWhiteSpace(adminAccount);
        var (executable, arguments) = CommandLineSplitter.Split(entry.Command);
        return new ManagedTask
        {
            Name = entry.Name,
            ExecutablePath = executable,
            Arguments = arguments,
            RunAs = RunAsAccount.SpecificAccount,
            AccountName = adminAccount,
            RunElevated = true,
            LaunchMode = LaunchMode.Service,
            Delay = delay,
            ImportedFrom = WillBeTurnedOff(entry) ? entry : null,
        };
    }

    /// <summary>
    /// True when converting the entry turns the original off. Only those are remembered: an entry that
    /// was already off (or cannot be turned off) must not be switched on when the service is uninstalled.
    /// </summary>
    public static bool WillBeTurnedOff(StartupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry is { CanDisable: true, IsEnabled: true };
    }

    /// <summary>Delays for several imported tasks: the default delay, then 5 s apart so they do not start all at once.</summary>
    public static TimeSpan StaggeredDelay(int index) => DefaultDelay + TimeSpan.FromSeconds(5 * index);
}
