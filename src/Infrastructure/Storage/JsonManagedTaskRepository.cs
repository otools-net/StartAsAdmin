using System.Text.Json;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>Stores managed tasks in an indented JSON file (small, human-readable, easy to back up).</summary>
public sealed class JsonManagedTaskRepository(string filePath) : IManagedTaskRepository
{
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

        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<List<ManagedTask>>(json, PipeJson.IndentedOptions) ?? [];
    }

    private void Store(List<ManagedTask> tasks) =>
        AtomicFile.WriteAllText(filePath, JsonSerializer.Serialize(tasks, PipeJson.IndentedOptions));
}
