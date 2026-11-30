using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Stores the list of managed tasks.</summary>
public interface IManagedTaskRepository
{
    /// <summary>All tasks ordered by <see cref="ManagedTask.Order"/> then name.</summary>
    IReadOnlyList<ManagedTask> GetAll();

    ManagedTask? Find(Guid id);

    /// <summary>Adds the task or replaces the one with the same id.</summary>
    void Save(ManagedTask task);

    /// <summary>Deletes the task. Returns false when it did not exist.</summary>
    bool Delete(Guid id);
}
