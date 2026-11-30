using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>
/// Creates a process with a given token on the interactive desktop. This is the step that avoids UAC:
/// the token is already elevated, so Windows never asks for consent (no ShellExecute, no "runas").
/// </summary>
internal static class ProcessStarter
{
    public const string InteractiveDesktop = @"winsta0\default";

    public static StartedProcess Start(SafeTokenHandle token, string commandLine, string? workingDirectory, IntPtr environment, bool hidden)
    {
        // CreateProcessAsUser may modify the command-line buffer, so it must be writable memory.
        var commandLineBuffer = Marshal.StringToHGlobalUni(commandLine);
        var desktopBuffer = Marshal.StringToHGlobalUni(InteractiveDesktop);
        try
        {
            var startupInfo = CreateStartupInfo(desktopBuffer, hidden);
            var flags = CREATE_UNICODE_ENVIRONMENT | (hidden ? CREATE_NO_WINDOW : 0);
            if (!NativeMethods.CreateProcessAsUser(token, null, commandLineBuffer, IntPtr.Zero, IntPtr.Zero, false, flags,
                    environment, ExistingDirectoryOrNull(workingDirectory), ref startupInfo, out var processInfo))
            {
                var error = Marshal.GetLastPInvokeError();
                throw new Win32Exception(error, UiText.Format(InfrastructureStrings.Launch_CouldNotStart, commandLine, new Win32Exception(error).Message));
            }

            NativeMethods.CloseHandle(processInfo.hThread);
            return new StartedProcess(new SafeProcessHandle(processInfo.hProcess, ownsHandle: true), processInfo.dwProcessId);
        }
        finally
        {
            Marshal.FreeHGlobal(commandLineBuffer);
            Marshal.FreeHGlobal(desktopBuffer);
        }
    }

    private static STARTUPINFOW CreateStartupInfo(IntPtr desktop, bool hidden) => new()
    {
        cb = Marshal.SizeOf<STARTUPINFOW>(),
        lpDesktop = desktop,
        dwFlags = STARTF_USESHOWWINDOW,
        wShowWindow = hidden ? SW_HIDE : SW_SHOWNORMAL,
    };

    private static string? ExistingDirectoryOrNull(string? directory) =>
        !string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory) ? directory : null;
}
