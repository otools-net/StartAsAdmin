using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Security;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// Relaunches the app with the "runas" verb. This prompts for the Admin account once, which is fine:
/// it happens only when <i>configuring</i> StartAsAdmin, never when managed tasks start at logon.
/// The exe that gets elevated is chosen by <see cref="ElevationTarget"/>.
/// </summary>
public sealed class ElevationService(AppSession session, IServiceInstaller installer) : IElevationService
{
    private const string RunAsVerb = "runas";
    private const string AppExecutableName = "StartAsAdmin.exe";
    private const int ErrorCancelled = 1223;

    public bool IsElevated => session.IsElevated;

    public bool RestartElevated(StartAction startAction)
    {
        var startInfo = new ProcessStartInfo(ResolveTarget())
        {
            UseShellExecute = true,
            Verb = RunAsVerb,
        };
        foreach (var argument in AppArguments.ForElevatedRestart(session.InteractiveUserSid, startAction))
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            Process.Start(startInfo);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return false;
        }

        Application.Current.Shutdown();
        return true;
    }

    private string ResolveTarget()
    {
        var current = Environment.ProcessPath ?? throw new InvalidOperationException("Unknown app path.");
        var installed = Path.Combine(installer.InstallFolder, AppExecutableName);
        var installedExists = File.Exists(installed);
        return ElevationTarget.Choose(
            current,
            ExecutableTrustChecker.CheckExecutable(current).IsTrusted,
            FileVersionOf(current),
            installedExists ? installed : null,
            installedExists ? FileVersionOf(installed) : null);
    }

    private static Version? FileVersionOf(string path)
    {
        var info = FileVersionInfo.GetVersionInfo(path);
        return info.FileMajorPart == 0 && info.FileMinorPart == 0 && info.FileBuildPart == 0
            ? null
            : new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart);
    }
}
