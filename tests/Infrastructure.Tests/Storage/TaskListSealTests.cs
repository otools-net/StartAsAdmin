using Otools.Net.StartAsAdmin.Infrastructure.Storage;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Storage;

public sealed class TaskListSealTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly TaskListSeal _seal;
    private readonly JsonManagedTaskRepository _repository;

    public TaskListSealTests()
    {
        _seal = new TaskListSeal(_folder.File(Path.Combine("secure", "tasks.seal")));
        _repository = new JsonManagedTaskRepository(TasksFile, _seal);
    }

    private string TasksFile => _folder.File("tasks.json");

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Seal_MatchesOnlyTheSealedContent()
    {
        _seal.CompleteWrite("one"u8.ToArray());

        Assert.True(_seal.Matches("one"u8.ToArray()));
        Assert.False(_seal.Matches("two"u8.ToArray()));
    }

    [Fact]
    public void Seal_DuringAWrite_AcceptsOldAndNewContent()
    {
        _seal.CompleteWrite("old"u8.ToArray());

        _seal.BeginWrite("new"u8.ToArray());

        Assert.True(_seal.Matches("old"u8.ToArray()));
        Assert.True(_seal.Matches("new"u8.ToArray()));
        Assert.False(_seal.Matches("forged"u8.ToArray()));
    }

    [Fact]
    public void Seal_Missing_MatchesNothing() => Assert.False(_seal.Matches("x"u8.ToArray()));

    [Fact]
    public void Repository_SaveThenRead_StaysSealed()
    {
        _repository.Save(TestData.Task("A"));

        Assert.Single(_repository.GetAll());
        Assert.True(_seal.Matches(File.ReadAllBytes(TasksFile)));
    }

    [Fact]
    public void Repository_ListEditedOutsideTheService_IsRefused()
    {
        _repository.Save(TestData.Task("A"));
        File.WriteAllText(TasksFile, File.ReadAllText(TasksFile).Replace("Core Temp.exe", "evil.exe", StringComparison.Ordinal));

        var error = Assert.Throws<InvalidDataException>(() => _repository.GetAll());
        Assert.Equal(JsonManagedTaskRepository.TamperedMessage, error.Message);
    }

    [Fact]
    public void Repository_ExistingListWithoutSeal_IsAdoptedOnFirstRead()
    {
        new JsonManagedTaskRepository(TasksFile).Save(TestData.Task("A"));

        Assert.Single(_repository.GetAll());
        Assert.True(_seal.IsPresent);
    }
}
