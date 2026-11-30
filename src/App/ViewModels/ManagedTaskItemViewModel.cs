using System.Globalization;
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

    /// <summary>"Changed by PC\Admin on …" so an unexpected change stands out; null for tasks saved before stamping.</summary>
    public string? ChangedText => Task.LastChangedBy is { } user && Task.LastChangedAt is { } when
        ? $"Changed by {user} · {when.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)}"
        : null;

    public bool IsEnabled => Task.IsEnabled;

    public string StatusText => Task.IsEnabled ? "Enabled" : "Disabled";
}
