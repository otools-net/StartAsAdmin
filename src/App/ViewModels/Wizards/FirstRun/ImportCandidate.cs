using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Security;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>An existing startup entry the user may move to StartAsAdmin.</summary>
public sealed partial class ImportCandidate(StartupEntry entry) : ObservableObject
{
    [ObservableProperty]
    private bool _isSelected;

    public StartupEntry Entry { get; } = entry;

    public string Name => Entry.Name;

    public string Command => Entry.Command;

    /// <summary>Why to look twice before importing (per-user source, script host), or null.</summary>
    public string? Warning { get; } = StartupEntryRisk.Warnings(entry) is { Count: > 0 } warnings ? string.Join(" ", warnings) : null;
}
