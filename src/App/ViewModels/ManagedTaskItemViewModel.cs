using System.Globalization;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>One managed task as shown in the list.</summary>
public sealed class ManagedTaskItemViewModel(ManagedTask task)
{
    public ManagedTask Task { get; } = task;

    public string Name => Task.Name;

    public string CommandLine => Task.CommandLine;

    public string AccountText => Task.RunElevated ? UiText.Format(Strings.Tasks_AccountElevated, Task.AccountDisplay) : Task.AccountDisplay;

    public string ModeText => Task.LaunchMode == LaunchMode.Service ? Strings.Tasks_ModeService : Strings.Tasks_ModeScheduler;

    public string DelayText => Task.Delay == TimeSpan.Zero ? Strings.Tasks_DelayAtLogon : UiText.Format(Strings.Tasks_DelayAfterLogon, DurationFormatter.Format(Task.Delay));

    /// <summary>"Changed by PC\Admin on …" so an unexpected change stands out; null for tasks saved before stamping.</summary>
    public string? ChangedText => Task.LastChangedBy is { } user && Task.LastChangedAt is { } when
        ? UiText.Format(Strings.Tasks_ChangedBy, user, when.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
        : null;

    public bool IsEnabled => Task.IsEnabled;

    public string StatusText => Task.IsEnabled ? Strings.Common_Enabled : Strings.Common_Disabled;
}
