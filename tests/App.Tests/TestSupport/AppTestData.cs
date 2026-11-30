using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.Tests.TestSupport;

internal static class AppTestData
{
    public static readonly AppSession ElevatedSession = new("S-1-5-21-1", @"PC\Admin", true, StartAction.None);
    public static readonly AppSession ReadOnlySession = new("S-1-5-21-1", @"PC\User", false, StartAction.None);

    public static ManagedTask Task(string name = "Core Temp", bool enabled = true) => new()
    {
        Name = name,
        ExecutablePath = @"C:\Program Files\Core Temp\Core Temp.exe",
        RunAs = RunAsAccount.SpecificAccount,
        AccountName = @".\Admin",
        IsEnabled = enabled,
        Delay = TimeSpan.FromSeconds(10),
    };

    public static StartupEntry Entry(
        string name = "Core Temp",
        StartupSourceKind source = StartupSourceKind.Registry,
        StartupScope scope = StartupScope.CurrentUser,
        bool enabled = true) => new()
    {
        Id = $"{source}|{name}",
        Name = name,
        Command = $"\"C:\\Program Files\\{name}\\{name}.exe\" /min",
        Source = source,
        Scope = scope,
        Location = "loc",
        IsEnabled = enabled,
    };
}
