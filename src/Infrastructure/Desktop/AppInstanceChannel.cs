using System.ComponentModel;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>
/// <see cref="IAppInstanceChannel"/> with a named auto-reset event in the session's <c>Local\</c> namespace, so each
/// signed-in user (each session) has their own copy. The event allows full access to the account that created it and
/// only <i>signal</i> and <i>wait</i> to the signed-in user: the standard copy can wake an administrator copy, and the
/// only thing the signal does is show the window. Kernel objects created by an elevated process get the medium
/// integrity label by default, so the standard copy is not blocked by the integrity check either.
/// </summary>
/// <param name="name">The event name; tests pass their own.</param>
/// <param name="interactiveUserSid">The signed-in user (the elevated copy runs as the Admin account).</param>
public sealed class AppInstanceChannel(string name, SecurityIdentifier interactiveUserSid) : IAppInstanceChannel
{
    public const string DefaultName = @"Local\Otools.net.StartAsAdmin.App";

    /// <summary><c>OriginalFilename</c> of the app's exe (its assembly), unlike the service exe's.</summary>
    private const string AppOriginalFileName = "StartAsAdmin.dll";

    private const string VendorName = "Otools.net";

    /// <summary>ASFW_ANY: the copy that gets the signal may bring its window to the foreground.</summary>
    private const int AnyProcess = -1;

    public IAppInstanceListener? TryClaim()
    {
        try
        {
            var handle = EventWaitHandleAcl.Create(false, EventResetMode.AutoReset, name, out var createdNew, CreateSecurity());
            if (createdNew)
            {
                return new Listener(handle);
            }

            handle.Dispose();
            return null;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            // The name exists: created by an account that did not give this one access, or as another kind of object.
            return null;
        }
    }

    public InstanceSignalResult SignalOtherCopy()
    {
        try
        {
            if (!EventWaitHandleAcl.TryOpenExisting(name, EventWaitHandleRights.Modify | EventWaitHandleRights.Synchronize, out var handle))
            {
                return InstanceSignalResult.NotFound;
            }

            using (handle)
            {
                NativeMethods.AllowSetForegroundWindow(AnyProcess);
                handle.Set();
                return InstanceSignalResult.Signalled;
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            return InstanceSignalResult.AccessDenied;
        }
    }

    public bool IsOtherCopyRunning()
    {
        using var self = Process.GetCurrentProcess();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.Id != self.Id && process.SessionId == self.SessionId && IsAppProcess(process))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>True for the app's exe (installed, portable or a build), false for the service exe and anything else.</summary>
    public static bool IsAppImage(string? originalFileName, string? companyName) =>
        string.Equals(originalFileName, AppOriginalFileName, StringComparison.OrdinalIgnoreCase)
        && string.Equals(companyName, VendorName, StringComparison.Ordinal);

    private static bool IsAppProcess(Process process)
    {
        try
        {
            var path = process.MainModule?.FileName;
            if (path is null)
            {
                return false;
            }

            var info = FileVersionInfo.GetVersionInfo(path);
            return IsAppImage(info.OriginalFilename, info.CompanyName);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException or NotSupportedException)
        {
            // Protected, exited or foreign processes: not ours, or not readable anyway.
            return false;
        }
    }

    private EventWaitHandleSecurity CreateSecurity()
    {
        var security = new EventWaitHandleSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        using var identity = WindowsIdentity.GetCurrent();
        security.AddAccessRule(new EventWaitHandleAccessRule(identity.User!, EventWaitHandleRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new EventWaitHandleAccessRule(interactiveUserSid, EventWaitHandleRights.Modify | EventWaitHandleRights.Synchronize, AccessControlType.Allow));
        return security;
    }

    private sealed class Listener(EventWaitHandle handle) : IAppInstanceListener
    {
        private RegisteredWaitHandle? _registration;

        public void Listen(Action onShowRequested)
        {
            ArgumentNullException.ThrowIfNull(onShowRequested);
            _registration?.Unregister(null);
            _registration = ThreadPool.RegisterWaitForSingleObject(handle, (_, _) => onShowRequested(), null, Timeout.Infinite, executeOnlyOnce: false);
        }

        public void Dispose()
        {
            _registration?.Unregister(null);
            handle.Dispose();
        }
    }
}
