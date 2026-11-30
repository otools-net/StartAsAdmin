using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Storage;

public sealed class SqliteLaunchHistoryStoreTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly SqliteLaunchHistoryStore _store;

    public SqliteLaunchHistoryStoreTests() => _store = new SqliteLaunchHistoryStore(_folder.File("history.db"));

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Add_ThenGetRecent_RoundTripsSuccessfulLaunch()
    {
        var task = TestData.Task(delaySeconds: 5);
        var record = TestData.SuccessRecord(task, new LaunchContext(3, TestData.Logon, LaunchTrigger.Logon));

        var stored = _store.Add(record);

        Assert.True(stored.Id > 0);
        Assert.Equal(stored, Assert.Single(_store.GetRecent(10)));
    }

    [Fact]
    public void Add_FailedLaunch_KeepsNullsAndError()
    {
        var failed = LaunchRecord.Failed(TestData.Task(), new LaunchContext(1, TestData.Logon, LaunchTrigger.TestRun), "Access denied");

        _store.Add(failed);

        var read = Assert.Single(_store.GetRecent(10));
        Assert.False(read.Succeeded);
        Assert.Equal("Access denied", read.ErrorMessage);
        Assert.Null(read.StartedTime);
        Assert.Null(read.ProcessId);
        Assert.Equal(LaunchTrigger.TestRun, read.Trigger);
    }

    [Fact]
    public void GetRecent_ReturnsNewestFirstAndRespectsLimit()
    {
        var context = new LaunchContext(1, TestData.Logon, LaunchTrigger.Logon);
        foreach (var name in new[] { "first", "second", "third" })
        {
            _store.Add(LaunchRecord.Failed(TestData.Task(name), context, "x"));
        }

        Assert.Equal(["third", "second"], _store.GetRecent(2).Select(r => r.TaskName));
    }

    [Fact]
    public void Add_PrunesOldestBeyondMaxRows()
    {
        var context = new LaunchContext(1, TestData.Logon, LaunchTrigger.Logon);
        var task = TestData.Task();
        for (var i = 0; i < SqliteLaunchHistoryStore.MaxRows + 5; i++)
        {
            _store.Add(LaunchRecord.Failed(task, context, i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        var all = _store.GetRecent(int.MaxValue);
        Assert.Equal(SqliteLaunchHistoryStore.MaxRows, all.Count);
        Assert.Equal((SqliteLaunchHistoryStore.MaxRows + 4).ToString(System.Globalization.CultureInfo.InvariantCulture), all[0].ErrorMessage);
    }
}
