#region Purpose
// The project resources program.cs declared, handed to the concerns that wire across them.
#endregion

#region Design
// Each member exists only under its template flag, the same guard program.cs declares the project
// under, so an excluded service leaves no member behind and a concern reads a project only inside
// that guard. IngressResource (routes and references) and AcaNeonCompute (container-app scale) read
// it. Concerns that need one project take it as a parameter instead (PostgresResources).
#endregion

namespace TimeWarp.Architecture.Aspire;

internal sealed class AppHostProjects
{
#if api
  internal required IResourceBuilder<DotnetProjectResource> ApiServerResourceBuilder { get; init; }
#endif
#if grpc
  internal required IResourceBuilder<DotnetProjectResource> GrpcServerResourceBuilder { get; init; }
#endif
#if web
  internal required IResourceBuilder<DotnetProjectResource> WebServerResourceBuilder { get; init; }

  internal IResourceBuilder<DotnetProjectResource>? DevToolsHostResourceBuilder { get; init; }
#endif
}
