using Microsoft.Extensions.Hosting.WindowsServices;
using Otools.Net.StartAsAdmin.Infrastructure.Launching;
using Otools.Net.StartAsAdmin.Service;

// Helper verb: the service starts its own exe as SYSTEM inside the user's session to grant desktop
// access (see agents/architecture/service-launch.md). It must not start the host.
if (args.Length == 2 && args[0] == DesktopAccessGranter.HelperVerb)
{
    return DesktopAccessHelper.Run(args[1]);
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

builder.Services.AddStartAsAdminService(builder.Configuration, WindowsServiceHelpers.IsWindowsService());

await builder.Build().RunAsync().ConfigureAwait(false);
return 0;
