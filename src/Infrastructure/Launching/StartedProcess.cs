using Microsoft.Win32.SafeHandles;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>A process created by <see cref="ProcessStarter"/>; disposing closes the handle, not the process.</summary>
internal sealed class StartedProcess(SafeProcessHandle handle, int processId) : IDisposable
{
    public SafeProcessHandle Handle { get; } = handle;

    public int ProcessId { get; } = processId;

    public void Dispose() => Handle.Dispose();
}
