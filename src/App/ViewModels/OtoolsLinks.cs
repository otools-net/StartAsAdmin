namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>Another app published under Otools.net, shown on the About card.</summary>
public sealed record OtoolsApp(string Name, string Summary, Uri Page);

/// <summary>Fixed links shown on the About card.</summary>
public static class OtoolsLinks
{
    private const string GitHubHost = "github.com";
    private const string OrganizationName = "otools-net";

    /// <summary>The Otools.net home on GitHub.</summary>
    public static readonly Uri Organization = GitHub(OrganizationName);

    /// <summary>Other Otools.net apps.</summary>
    public static readonly IReadOnlyList<OtoolsApp> OtherApps =
    [
        new("SimpleFileExplorer", "A self-hosted web file explorer for your home media library.",
            GitHub($"{OrganizationName}/SimpleFileExplorer")),
        new("Librarion", "A self-hosted e-book library server for very large collections.",
            GitHub($"{OrganizationName}/Librarion")),
    ];

    private static Uri GitHub(string path) => new UriBuilder(Uri.UriSchemeHttps, GitHubHost) { Path = path }.Uri;
}
