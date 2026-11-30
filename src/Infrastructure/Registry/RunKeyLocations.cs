using Microsoft.Win32;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Registry;

/// <summary>The standard Run/RunOnce keys Windows reads at logon. See agents/domain/startup-sources.md.</summary>
public static class RunKeyLocations
{
    private const string CurrentVersion = @"Software\Microsoft\Windows\CurrentVersion";
    private const string CurrentVersion32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion";
    private const string Approved = CurrentVersion + @"\Explorer\StartupApproved";

    /// <summary>Per-user keys, read through <c>HKU\&lt;sid&gt;</c> so they work when the app runs elevated as another account.</summary>
    public static IReadOnlyList<RunKeyLocation> ForUser(string userSid)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userSid);
        return
        [
            new(RegistryHive.Users, $@"{userSid}\{CurrentVersion}\Run", $@"{userSid}\{Approved}\Run", StartupScope.CurrentUser, false),
            new(RegistryHive.Users, $@"{userSid}\{CurrentVersion}\RunOnce", null, StartupScope.CurrentUser, false),
        ];
    }

    /// <summary>Machine-wide keys (64-bit and 32-bit views).</summary>
    public static IReadOnlyList<RunKeyLocation> ForMachine() =>
    [
        new(RegistryHive.LocalMachine, $@"{CurrentVersion}\Run", $@"{Approved}\Run", StartupScope.AllUsers, false),
        new(RegistryHive.LocalMachine, $@"{CurrentVersion32}\Run", $@"{Approved}\Run32", StartupScope.AllUsers, true),
        new(RegistryHive.LocalMachine, $@"{CurrentVersion}\RunOnce", null, StartupScope.AllUsers, false),
        new(RegistryHive.LocalMachine, $@"{CurrentVersion32}\RunOnce", null, StartupScope.AllUsers, true),
    ];

    /// <summary>StartupApproved key that controls Startup folder items for the user.</summary>
    public static string UserStartupFolderApprovedKey(string userSid) => $@"{userSid}\{Approved}\StartupFolder";

    /// <summary>StartupApproved key that controls the common Startup folder.</summary>
    public static string MachineStartupFolderApprovedKey => $@"{Approved}\StartupFolder";
}
