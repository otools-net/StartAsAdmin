using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>One managed task as shown in the list.</summary>
public sealed class ManagedTaskItemViewModel(ManagedTask task)
{
    public ManagedTask Task { get; } = task;

    public string Name => Task.Name;

    public string CommandLine => Task.CommandLine;

    public string AccountText => Task.RunElevated ? $"{Task.AccountDisplay} · elevated" : Task.AccountDisplay;

    public string ModeText => Task.LaunchMode == LaunchMode.Service ? "Service (visible on desktop)" : "Task Scheduler (no UI)";

    public string DelayText => Task.Delay == TimeSpan.Zero ? "At logon" : $"{DurationFormatter.Format(Task.Delay)} after logon";

    public bool IsEnabled => Task.IsEnabled;

    public string StatusText => Task.IsEnabled ? "Enabled" : "Disabled";
}
