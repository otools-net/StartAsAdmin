using Microsoft.Win32.TaskScheduler;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Scheduler;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Scheduler;

public sealed class ScheduledTaskStartupProviderTests
{
    private readonly ScheduledTaskStartupProvider _provider = new(TaskService.Instance);

    [Fact]
    public void GetEntries_SkipsWindowsAndOwnTasks()
    {
        var entries = _provider.GetEntries();

        Assert.DoesNotContain(entries, e => e.Location.StartsWith(@"\Microsoft", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(entries, e => e.Location.StartsWith(ScheduledTaskRegistrar.FolderPath, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void GetEntries_ReturnsScheduledTaskEntriesWithPaths()
    {
        var entries = _provider.GetEntries();

        Assert.All(entries, e =>
        {
            Assert.Equal(StartupSourceKind.ScheduledTask, e.Source);
            Assert.False(string.IsNullOrEmpty(e.FilePath));
            Assert.True(e.RequiresElevation);
        });
    }
}
