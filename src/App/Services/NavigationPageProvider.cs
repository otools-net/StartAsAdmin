using Microsoft.Extensions.DependencyInjection;
using Wpf.Ui.Abstractions;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Lets WPF-UI's NavigationView create pages through the DI container.</summary>
public sealed class NavigationPageProvider(IServiceProvider serviceProvider) : INavigationViewPageProvider
{
    public object? GetPage(Type pageType) => serviceProvider.GetRequiredService(pageType);
}
