namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Where the files copied to Program Files come from (the app's own folder, or the zip inside the portable exe).</summary>
public interface IInstallPayload
{
    /// <summary>Makes <paramref name="targetFolder"/> an exact copy of the payload (stale files are deleted).</summary>
    void DeployTo(string targetFolder);
}
