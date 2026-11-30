using System.Collections;
using NSubstitute;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.Services;

public sealed class ElevationHardeningTests
{
    private const string Downloads = @"C:\Users\me\Downloads\StartAsAdmin.exe";
    private const string Installed = @"C:\Program Files\Otools.net\StartAsAdmin\StartAsAdmin.exe";
    private static readonly Version _v1 = new(1, 0, 0);
    private static readonly Version _v2 = new(2, 0, 0);

    [Fact]
    public void Target_UntrustedCopySameVersionAsInstalled_ElevatesItSoItCanRepair() =>
        Assert.Equal(Downloads, ElevationTarget.Choose(Downloads, false, _v1, Installed, _v1));

    [Fact]
    public void Target_UntrustedCopyOlderThanInstalled_ElevatesInstalledCopy() =>
        Assert.Equal(Installed, ElevationTarget.Choose(Downloads, false, _v1, Installed, _v2));

    [Fact]
    public void Target_UntrustedCopyNewerThanInstalled_ElevatesItSoItCanUpgrade() =>
        Assert.Equal(Downloads, ElevationTarget.Choose(Downloads, false, _v2, Installed, _v1));

    [Fact]
    public void Target_UntrustedCopyWithUnknownVersion_ElevatesInstalledCopy() =>
        Assert.Equal(Installed, ElevationTarget.Choose(Downloads, false, null, Installed, _v1));

    [Fact]
    public void Target_NotInstalledYet_ElevatesTheRunningCopy() =>
        Assert.Equal(Downloads, ElevationTarget.Choose(Downloads, false, _v1, null, null));

    [Fact]
    public void Target_TrustedRunningCopy_IsKept() =>
        Assert.Equal(@"D:\Tools\StartAsAdmin.exe", ElevationTarget.Choose(@"D:\Tools\StartAsAdmin.exe", true, _v1, Installed, _v2));

    [Fact]
    public void RiskyEnvironment_FindsInjectionVariablesOnly()
    {
        var variables = new Hashtable
        {
            ["PATH"] = @"C:\Windows",
            ["DOTNET_STARTUP_HOOKS"] = @"C:\Users\me\hook.dll",
            ["cor_profiler_path"] = @"C:\Users\me\p.dll",
            ["CORECLR_PROFILER"] = string.Empty,
        };

        Assert.Equal(["cor_profiler_path", "DOTNET_STARTUP_HOOKS"], RiskyEnvironment.Find(variables));
    }

    [Fact]
    public void MainWindow_ElevatedWithRiskyVariables_ShowsWarning()
    {
        var vm = MainWindow(AppTestData.ElevatedSession with { RiskyEnvironmentVariables = ["COR_PROFILER_PATH"] });

        Assert.Contains("COR_PROFILER_PATH", vm.EnvironmentWarning, StringComparison.Ordinal);
    }

    [Fact]
    public void MainWindow_ReadOnlyOrClean_ShowsNoWarning()
    {
        Assert.Null(MainWindow(AppTestData.ReadOnlySession with { RiskyEnvironmentVariables = ["COR_PROFILER_PATH"] }).EnvironmentWarning);
        Assert.Null(MainWindow(AppTestData.ElevatedSession).EnvironmentWarning);
    }

    private static MainWindowViewModel MainWindow(AppSession session) => new(
        session, Substitute.For<IElevationService>(), Substitute.For<IServiceInstaller>(),
        Substitute.For<ISettingsService>(), Substitute.For<IWizardService>(), Substitute.For<INotificationService>());
}
