using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Current app settings with change persistence.</summary>
public interface ISettingsService
{
    AppSettings Current { get; }

    void Update(Func<AppSettings, AppSettings> change);
}
