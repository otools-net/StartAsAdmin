using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Storage;

public sealed class JsonManagedTaskRepositoryTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly JsonManagedTaskRepository _repository;

    public JsonManagedTaskRepositoryTests() => _repository = new JsonManagedTaskRepository(_folder.File("tasks.json"));

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void GetAll_NoFile_ReturnsEmpty() => Assert.Empty(_repository.GetAll());

    [Fact]
    public void Save_ThenFind_RoundTripsEveryField()
    {
        var task = TestData.Task(delaySeconds: 20, mode: LaunchMode.TaskScheduler) with
        {
            Arguments = "/min",
            WorkingDirectory = @"D:\work",
            RunElevated = false,
            AllowUntrustedLocation = true,
            Order = 3,
            ImportedFrom = new StartupEntry
            {
                Id = "reg|HKU\\S-1-5-21-1\\Run|Core Temp",
                Name = "Core Temp",
                Command = "\"C:\\Core Temp.exe\"",
                Source = StartupSourceKind.Registry,
                Scope = StartupScope.CurrentUser,
                Location = "HKU\\S-1-5-21-1\\Run",
            },
        };

        _repository.Save(task);

        Assert.Equal(task, new JsonManagedTaskRepository(_folder.File("tasks.json")).Find(task.Id));
    }

    [Fact]
    public void Save_ExistingId_Replaces()
    {
        var task = TestData.Task();
        _repository.Save(task);

        _repository.Save(task with { Name = "Renamed" });

        Assert.Equal("Renamed", Assert.Single(_repository.GetAll()).Name);
    }

    [Fact]
    public void GetAll_OrdersByOrderThenName()
    {
        _repository.Save(TestData.Task("B") with { Order = 1 });
        _repository.Save(TestData.Task("A") with { Order = 1 });
        _repository.Save(TestData.Task("Z") with { Order = 0 });

        Assert.Equal(["Z", "A", "B"], _repository.GetAll().Select(t => t.Name));
    }

    [Fact]
    public void Delete_ReturnsWhetherTaskExisted()
    {
        var task = TestData.Task();
        _repository.Save(task);

        Assert.True(_repository.Delete(task.Id));
        Assert.False(_repository.Delete(task.Id));
        Assert.Empty(_repository.GetAll());
    }

    [Fact]
    public void File_IsHumanReadableJsonWithEnumNames()
    {
        _repository.Save(TestData.Task());

        var json = File.ReadAllText(_folder.File("tasks.json"));

        Assert.Contains("\"launchMode\": \"Service\"", json, StringComparison.Ordinal);
        Assert.Contains(Environment.NewLine, json, StringComparison.Ordinal);
    }
}
