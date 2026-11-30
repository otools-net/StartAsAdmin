using System.ComponentModel;
using System.Diagnostics;
using System.Windows;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// Relaunches the app with the "runas" verb. This prompts for the Admin account once, which is fine:
/// it happens only when <i>configuring</i> StartAsAdmin, never when managed tasks start at logon.
/// </summary>
public sealed class ElevationService(AppSession session) : IElevationService
{
    private const string RunAsVerb = "runas";
    private const int ErrorCancelled = 1223;

    public bool IsElevated => session.IsElevated;

    public bool RestartElevated(StartAction startAction)
    {
        var startInfo = new ProcessStartInfo(Environment.ProcessPath ?? throw new InvalidOperationException("Unknown app path."))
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
}
