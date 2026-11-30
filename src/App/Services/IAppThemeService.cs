using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Applies the light/dark/system theme.</summary>
public interface IAppThemeService
{
    void Apply(AppThemePreference preference);
}
