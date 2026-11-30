using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// The portable build (<c>build/publish.ps1 -Portable</c>) is one exe that embeds the normal folder layout
/// as a zip resource. This decides where installed files and the user guide come from.
/// </summary>
public static class PortablePackage
{
    /// <summary>Logical name of the embedded zip (set in the App project file).</summary>
    public const string ResourceName = "StartAsAdmin.Payload.zip";

    private const string HelpFolderName = "Help";

    public static bool IsPortable => typeof(PortablePackage).Assembly.GetManifestResourceInfo(ResourceName) is not null;

    /// <summary>The files to copy to Program Files on install.</summary>
    public static IInstallPayload CreateInstallPayload() =>
        IsPortable ? new ZipInstallPayload(OpenZip) : new FolderInstallPayload(AppContext.BaseDirectory);

    /// <summary>
    /// The user guide folder: <c>Help\</c> next to the exe, or (portable) a copy extracted from the zip into
    /// <paramref name="extractionRoot"/>. Markdown only, so a user-writable location is fine.
    /// </summary>
    public static string ResolveHelpFolder(string extractionRoot)
    {
        var besideExe = Path.Combine(AppContext.BaseDirectory, HelpFolderName);
        if (!IsPortable || Directory.Exists(besideExe))
        {
            return besideExe;
        }

        var version = Core.ProductVersion.Of(typeof(PortablePackage).Assembly);
        var folder = Path.Combine(extractionRoot, $"{HelpFolderName}-{version}");
        try
        {
            new ZipInstallPayload(OpenZip).ExtractFolder(HelpFolderName, folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // Without the guide the app still works; the Help page shows "no topics".
            App.LogError("Could not extract the user guide from the portable package", ex);
        }

        return folder;
    }

    private static Stream OpenZip() =>
        typeof(PortablePackage).Assembly.GetManifestResourceStream(ResourceName)
        ?? throw new InvalidOperationException("The portable package is incomplete (embedded files are missing).");
}
