using System.Collections.ObjectModel;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.ManagedTasks;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>Optional: move programs that currently prompt for the admin password into StartAsAdmin.</summary>
public sealed class ImportStepViewModel(IStartupCatalog catalog) : WizardStepViewModel
{
    public override string Title => "Move existing programs";

    public override string Description =>
        "Tick the programs that ask for the admin password at logon (for example Core Temp). They will start through StartAsAdmin instead and their original entry is turned off. You can skip this.";

    public ObservableCollection<ImportCandidate> Candidates { get; } = [];

    public IEnumerable<ImportCandidate> Selected => Candidates.Where(c => c.IsSelected);

    public bool HasCandidates => Candidates.Count > 0;

    public override async Task OnEnteredAsync()
    {
        if (Candidates.Count > 0)
        {
            return;
        }

        var result = await catalog.GetAllAsync();
        foreach (var entry in result.Entries.Where(e => e.IsEnabled && e.CanDisable))
        {
            Candidates.Add(new ImportCandidate(entry));
        }

        OnPropertyChanged(nameof(HasCandidates));
    }

    /// <summary>Creates a managed task per selected entry and disables the original entries.</summary>
    public async Task<int> ImportSelectedAsync(IStartAsAdminService service, string adminAccount)
    {
        var selected = Selected.ToList();
        for (var i = 0; i < selected.Count; i++)
        {
            var task = ManagedTaskFactory.FromStartupEntry(selected[i].Entry, adminAccount, ManagedTaskFactory.StaggeredDelay(i)) with { Order = i };
            await service.SaveTaskAsync(task);
            await catalog.SetEnabledAsync(selected[i].Entry, false);
        }

        return selected.Count;
    }
}
