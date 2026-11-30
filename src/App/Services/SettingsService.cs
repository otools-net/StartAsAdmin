using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Keeps settings in memory and writes every change to disk.</summary>
public sealed class SettingsService(AppSettingsStore store) : ISettingsService
{
    public AppSettings Current { get; private set; } = store.Load();

    public void Update(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        Current = change(Current);
        store.Save(Current);
    }
}
