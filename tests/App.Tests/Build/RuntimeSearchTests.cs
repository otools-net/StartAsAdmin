using System.Xml.Linq;

namespace Otools.Net.StartAsAdmin.App.Tests.Build;

/// <summary>
/// The elevated app and the SYSTEM service look for the .NET runtime only in admin-only places (ADR-005): the
/// global install when framework-dependent, their own folder when self-contained. "Global" in a self-contained
/// build finds no runtime at all, and the service then fails to start (timeout 7009 / hostpolicy.dll not found).
/// </summary>
public sealed class RuntimeSearchTests
{
    [Theory]
    [InlineData(@"src\App\Otools.Net.StartAsAdmin.App.csproj")]
    [InlineData(@"src\Service\Otools.Net.StartAsAdmin.Service.csproj")]
    public void AppHostSearch_IsGlobalWhenFrameworkDependent_AndAppLocalWhenSelfContained(string project)
    {
        var settings = XDocument.Load(Path.Combine(RepositoryRoot(), project))
            .Descendants("AppHostDotNetSearch")
            .ToDictionary(e => (string?)e.Attribute("Condition") ?? string.Empty, e => e.Value.Trim(), StringComparer.Ordinal);

        Assert.Equal(2, settings.Count);
        Assert.Equal("AppLocal", settings["'$(SelfContained)' == 'true'"]);
        Assert.Equal("Global", settings["'$(SelfContained)' != 'true'"]);
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Otools.Net.StartAsAdmin.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
