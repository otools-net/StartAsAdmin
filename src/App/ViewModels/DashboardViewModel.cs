using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>Startup timings at a glance, similar to Task Manager's startup view.</summary>
public sealed partial class DashboardViewModel(IStartAsAdminService service, TimeProvider timeProvider) : ObservableObject
{
    public const int HistorySize = 200;
    public const int BootHistorySize = 10;
    public const int RecentLaunchCount = 15;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>Shown when the service moved a possibly forged task list aside (see ADR-004).</summary>
    [ObservableProperty]
    private string? _quarantineMessage;

    [ObservableProperty]
    private string _lastBootText = "—";

    [ObservableProperty]
    private string _lastBootDetail = Strings.Dashboard_NoBootMeasured;

    [ObservableProperty]
    private string _appsReadyText = "—";

    [ObservableProperty]
    private string _appsReadyDetail = Strings.Dashboard_NoLogonRecorded;

    [ObservableProperty]
    private string _enabledTasksText = "0";

    [ObservableProperty]
    private string _failuresText = "0";

    public ObservableCollection<TimingBar> LastLogonBars { get; } = [];

    public ObservableCollection<TimingBar> BootBars { get; } = [];

    public ObservableCollection<LaunchRow> RecentLaunches { get; } = [];

    public bool HasLastLogonBars => LastLogonBars.Count > 0;

    public bool HasBootBars => BootBars.Count > 0;

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var tasks = await service.GetTasksAsync();
            var launches = await service.GetLaunchHistoryAsync(HistorySize);
            var boots = await service.GetBootHistoryAsync(BootHistorySize);
            var status = await service.GetStatusAsync();
            QuarantineMessage = DescribeQuarantine(status?.QuarantinedTaskLists);
            Apply(DashboardSnapshot.Create(launches, boots, tasks, timeProvider.GetUtcNow()), launches);
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            ErrorMessage = ServiceErrors.Describe(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Apply(DashboardSnapshot snapshot, IReadOnlyList<LaunchRecord> launches)
    {
        LastBootText = DurationFormatter.Format(snapshot.LastBoot?.TotalDuration);
        LastBootDetail = snapshot.LastBoot is { } boot
            ? UiText.Format(Strings.Dashboard_DesktopAfter, DurationFormatter.Format(boot.MainPathDuration), FormatWhen(boot.BootTime))
            : Strings.Dashboard_BootTimingUnavailable;
        AppsReadyText = DurationFormatter.Format(snapshot.AllAppsReadyAfter);
        AppsReadyDetail = snapshot.LastLogon is { } logon ? UiText.Format(Strings.Dashboard_AfterLogonAt, FormatWhen(logon)) : Strings.Dashboard_NoLogonRecorded;
        EnabledTasksText = snapshot.EnabledTaskCount.ToString(CultureInfo.CurrentCulture);
        FailuresText = snapshot.FailuresInWindow.ToString(CultureInfo.CurrentCulture);

        Replace(LastLogonBars, snapshot.LastLogonBars);
        Replace(BootBars, snapshot.BootBars);
        Replace(RecentLaunches, launches.Take(RecentLaunchCount).Select(LaunchRow.From));
        OnPropertyChanged(nameof(HasLastLogonBars));
        OnPropertyChanged(nameof(HasBootBars));
    }

    internal static string? DescribeQuarantine(IReadOnlyList<string>? files) =>
        files is { Count: > 0 }
            ? UiText.Format(Strings.Dashboard_Quarantine, string.Join(", ", files))
            : null;

    private static string FormatWhen(DateTimeOffset time) => time.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
