using System.Text;
using System.Text.Json;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>Stores managed tasks in an indented JSON file (small, human-readable, easy to back up).</summary>
/// <param name="filePath">The task list file.</param>
/// <param name="seal">
/// Optional integrity seal (the service passes one; read-only callers such as uninstall do not). A list that
/// does not match its seal is refused with <see cref="InvalidDataException"/>; a list without a seal yet
/// (first start after an upgrade) is adopted.
/// </param>
public sealed class JsonManagedTaskRepository(string filePath, TaskListSeal? seal = null) : IManagedTaskRepository
{
    public const string TamperedMessage =
        "The task list was changed outside StartAsAdmin, so no task is started from it. Restart the service: it moves "
        + "the list aside and shows it on the Dashboard.";

    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private readonly Lock _sync = new();

    public IReadOnlyList<ManagedTask> GetAll()
    {
        lock (_sync)
        {
            return Load()
                .OrderBy(t => t.Order)
                .ThenBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
    }

    public ManagedTask? Find(Guid id)
    {
        lock (_sync)
        {
            return Load().FirstOrDefault(t => t.Id == id);
        }
    }

    public void Save(ManagedTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        lock (_sync)
        {
            var tasks = Load();
            tasks.RemoveAll(t => t.Id == task.Id);
            tasks.Add(task);
            Store(tasks);
        }
    }

    public bool Delete(Guid id)
    {
        lock (_sync)
        {
            var tasks = Load();
            var removed = tasks.RemoveAll(t => t.Id == id) > 0;
            if (removed)
            {
                Store(tasks);
            }

            return removed;
        }
    }

    private List<ManagedTask> Load()
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        var content = File.ReadAllBytes(filePath);
        VerifySeal(content);
        return JsonSerializer.Deserialize<List<ManagedTask>>(content, PipeJson.IndentedOptions) ?? [];
    }

    private void VerifySeal(byte[] content)
    {
        if (seal is null)
        {
            return;
        }

        if (!seal.IsPresent)
        {
            seal.CompleteWrite(content);
        }
        else if (!seal.Matches(content))
        {
            throw new InvalidDataException(TamperedMessage);
        }
    }

    private void Store(List<ManagedTask> tasks)
    {
        var content = _utf8.GetBytes(JsonSerializer.Serialize(tasks, PipeJson.IndentedOptions));
        seal?.BeginWrite(content);
        AtomicFile.WriteAllBytes(filePath, content);
        seal?.CompleteWrite(content);
    }
}
