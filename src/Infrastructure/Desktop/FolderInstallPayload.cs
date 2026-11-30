namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Normal (folder) build: the app's own folder, including <c>service\</c> and <c>Help\</c>, is the payload.</summary>
public sealed class FolderInstallPayload(string sourceFolder) : IInstallPayload
{
    public void DeployTo(string targetFolder)
    {
        var source = Path.GetFullPath(sourceFolder);
        var target = Path.GetFullPath(targetFolder);
        if (string.Equals(source.TrimEnd('\\'), target.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        DirectoryCopier.Mirror(source, target);
    }
}
