using Microsoft.Win32;
using Microsoft.Win32.TaskScheduler;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Folders;
using Otools.Net.StartAsAdmin.Infrastructure.Registry;
using Otools.Net.StartAsAdmin.Infrastructure.Scheduler;

namespace Otools.Net.StartAsAdmin.Infrastructure.Startup;

/// <summary>Builds the standard providers for the interactive user identified by SID.</summary>
public static class StartupSources
{
    public static IReadOnlyList<IStartupSourceProvider> CreateProviders(string userSid, TimeProvider timeProvider)
    {
        var runKeys = RunKeyLocations.ForUser(userSid).Concat(RunKeyLocations.ForMachine()).ToList();
        var folders = new[]
        {
            new StartupFolderLocation(UserProfilePaths.GetStartupFolder(userSid), StartupScope.CurrentUser,
                RegistryHive.Users, RunKeyLocations.UserStartupFolderApprovedKey(userSid)),
            new StartupFolderLocation(UserProfilePaths.GetCommonStartupFolder(), StartupScope.AllUsers,
                RegistryHive.LocalMachine, RunKeyLocations.MachineStartupFolderApprovedKey),
        };

        return
        [
            new RegistryRunProvider(runKeys, timeProvider),
            new StartupFolderProvider(folders, new ShellLinkShortcutResolver(), timeProvider),
            new ScheduledTaskStartupProvider(TaskService.Instance),
        ];
    }
}
