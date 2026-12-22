#region Purpose
// This app's TimeWarp DevTools host: the DevTools shell with the plugins this app composes.
#endregion

#region Design
// The shell is a library and each app composes its own host (timewarp-dev-tools,
// documentation/writing-a-plugin.md). Plugins are added at build time in the AddTimeWarpDevTools
// callback; there is no runtime discovery. AddState registers the State inspector (plugin id
// state, route /state, task 597): it maps POST /ingest/spans and POST /ingest/manifest, which
// web-server's exporter and web-spa's Debug WASM exporter post to. Its Development CORS policy
// allows the browser origins the AppHost passes in TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS
// (web-server's endpoints) and TimeWarp__State__DevTools__CorsOrigins (the ingress origins), and
// only those. The shell appends About after the registered plugins.
// Aspire starts this host in source/container-apps/web/projects/dev-tools-host. Only use the
// solution at that fixed location (its name is rewritten on generation). Diagrams uses its own
// configured root first, then falls back to Repo Explorer. Muundo draws the solution's project dependencies.
// DomainClassModelReader supplies the domain profile and avatar limits that the plain
// RamaniClassModelReader registered by AddRamaniDiagrams cannot resolve (CM010 and CM015).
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
    string repositoryRoot = Path.GetFullPath("../../../../..", webApplicationBuilder.Environment.ContentRootPath);
    if (File.Exists(Path.Combine(repositoryRoot, "timewarp-architecture.slnx")))
    {
      webApplicationBuilder.Configuration["RepoExplorer:RepositoryRoot"] ??= repositoryRoot;
    }

    webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder =>
    {
      devToolsBuilder.AddState();
      devToolsBuilder.AddRepoExplorer();
      devToolsBuilder.AddDiagrams();
      devToolsBuilder.ServiceCollection.AddMuundoDiagrams();
      devToolsBuilder.ServiceCollection.AddDiagramModelReader<DomainClassModelReader>();
    });
    webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapStaticAssets();
    webApplication.MapTimeWarpDevTools();
    webApplication.Run();
  }
}
