#region Purpose
// This app's TimeWarp DevTools host: the DevTools shell with the plugins this app composes.
#endregion

#region Design
// The shell is a library and each app composes its own host (timewarp-dev-tools,
// documentation/writing-a-plugin.md). Plugins are added at build time in the AddTimeWarpDevTools
// callback; there is no runtime discovery. None is added yet, so the page is the shell's built-in
// About plugin. The run-graph plugin (task 422) and, once published, TimeWarp.DevTools.State are
// added here, not in a second host.
// The AppHost adds this project in run mode only (TimeWarp.DevTools.Hosting, resource
// timewarp-dev-tools, see web-server-resource.cs). It excludes the launch profile, so the host binds
// the http endpoint Aspire allocates (ASPNETCORE_URLS) and runs as Development.
// Development only: no authentication, no service defaults, never published.
// UseStaticWebAssets attaches the static web assets manifest in every environment, so
// MapStaticAssets finds _framework/blazor.web.js and the shell's _content files when the host runs
// from its build output.
#endregion

namespace TimeWarp.Architecture.Web.DevToolsHost;

internal static class Program
{
  public static void Main(string[] args)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);
    webApplicationBuilder.WebHost.UseStaticWebAssets();
    webApplicationBuilder.AddTimeWarpDevTools();
    webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapStaticAssets();
    webApplication.MapTimeWarpDevTools();
    webApplication.Run();
  }
}
