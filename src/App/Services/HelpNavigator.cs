using Microsoft.Extensions.DependencyInjection;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.App.Views;
using Otools.Net.StartAsAdmin.App.Views.Pages;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Opens the Help page on a specific topic (the "?" buttons on each page).</summary>
public sealed class HelpNavigator(HelpViewModel help, IServiceProvider services)
{
    public void Show(string topicSlug)
    {
        help.Show(topicSlug);
        services.GetRequiredService<MainWindow>().Navigate(typeof(HelpPage));
    }
}
