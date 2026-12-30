#region Purpose
// Composes the Aspire distributed application: service resources plus YARP ingress, gated by template feature flags.
#endregion

#region Design
// Deploy guidance (operator map: target matrix, publish/deploy commands, production-safety rules, secrets,
// migrations per target, ingress topology, runtime neutrality) lives in skills/tw-deploy/SKILL.md; the
// Design regions of this project's files are its record. Keep the two in sync when publish-mode wiring changes. Deploying is
// `dev deploy` / `dev deprovision`, run by an operator. A merge never deploys; the app workflow's deploy job runs
// `dev deploy` on a published release or a manual dispatch. `dev deploy --target <t>`
// publishes, deploys, migrates when the app has a database, smokes the ingress, and prints the URL.
// `dev deploy migrate` and `dev open` remain the one-step verbs (kind: `dev open` keeps a kubectl
// port-forward of the ingress controller). Both wrap the by-hand commands recorded here.
// Preprocessor blocks mirror the dotnet-new template flags (api/grpc/web/yarp/postgres) so excluded services leave no trace.
// Project resource names (see constants.cs) MUST equal ServiceNames.* in foundation-contracts — Aspire keys the
// injected services__{name}__{endpoint}__0 env vars by resource name, and Web.Server's https+http://{name} named
// clients resolve through them; a mismatch fails the first server-side call.
// Each concern lives in its own type, and its Design region holds that concern's reasoning:
//   PublishTarget (publish-target.cs): Publish:Target and the compute environment (Compose,
//     Kubernetes, aca, aca-neon), with each target's production-safety posture;
//   WebServerResource (web-server-resource.cs): run-mode exposure, State DevTools and the DevTools
//     host, published Entra parameters, mock-auth opt-in, and the aca/aca-neon public app when there is no yarp flag;
//   PostgresResources (postgres-resources.cs): the database per target and web-migrations;
//   IngressResource (ingress-resource.cs): the YARP ingress, its ports, routes and health check;
//   AcaNeonCompute (aca-neon-compute.cs): aca-neon container-app scale;
//   SigNozDashboardLink (signoz-dashboard-link.cs): the optional SigNoz dashboard link.
//   SecondaryOtlpExport (secondary-otlp-export.cs): optional run-mode export to a second OTLP collector.
// This file declares the project resources under their template flags, adds the references between
// them, and calls each concern in the order the model needs: web-server's own wiring and its api/grpc
// references come before Postgres, because AddEFMigrations snapshots web-server's environment onto
// ef-tool-web-migrations at the time it runs. AppHostProjects carries the declared projects to the
// concerns that wire across them; its members exist only under the same flags.
// webServer references itself so server-rendered (Auto) components can resolve their own API via service discovery.
// Container images: there are no hand-written Dockerfiles. `aspire publish` builds each
// AddDotnetProject resource's image with the .NET SDK container build (Microsoft.NET.Sdk.Web enables it by
// default). Run mode hosts the yarp project so the trusted-proxy middleware is the process
// behind the pinned http port. Publish mode keeps the AddYarp container image. No ContainerRepository /
// ContainerFamily / ContainerBaseImage properties are set: Aspire supplies the repository and tag per
// resource, and the SDK picks the aspnet base image matching the project's TFM, so a .NET bump needs no
// image edit. Add those properties to a server csproj only when a deployment target actually needs a
// different base image (e.g. chiseled/alpine).
// Web.Server is Postgres' only consumer (see PostgresResources). With no YARP ingress, on aca and
// aca-neon web-server is the public container app.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal class Program
{
  private static void Main(string[] args)
  {
    IDistributedApplicationBuilder distributedApplicationBuilder = DistributedApplication.CreateBuilder(args);
    SigNozDashboardLink.Add(distributedApplicationBuilder);
    var publishTarget = PublishTarget.Declare(distributedApplicationBuilder);

#if api
    IResourceBuilder<DotnetProjectResource> apiServerResourceBuilder = distributedApplicationBuilder
      .AddDotnetProject(ApiServerProjectResourceName, ApiServerProjectPath, projectResourceOptions => projectResourceOptions.LaunchProfileName = "Api.Server")
      .WithScalar();
#endif
#if grpc
    IResourceBuilder<DotnetProjectResource> grpcServerResourceBuilder = distributedApplicationBuilder.AddDotnetProject(GrpcServerProjectResourceName, GrpcServerProjectPath, projectResourceOptions => projectResourceOptions.LaunchProfileName = "Grpc.Server");
#endif
#if web
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder = distributedApplicationBuilder.AddDotnetProject(WebServerProjectResourceName, WebServerProjectPath, projectResourceOptions => projectResourceOptions.LaunchProfileName = "Web.Server");
    if (distributedApplicationBuilder.ExecutionContext.IsPublishMode)
    {
      webServerResourceBuilder.WithEnvironment("Publish__Target", publishTarget.Name);
    }

    IResourceBuilder<DotnetProjectResource>? devToolsHostResourceBuilder = WebServerResource.Configure(distributedApplicationBuilder, webServerResourceBuilder);

#if api
    webServerResourceBuilder.WithReference(apiServerResourceBuilder);
#endif
#if grpc
    webServerResourceBuilder.WithReference(grpcServerResourceBuilder);
#endif
#if postgres
    PostgresResources.AddTo(distributedApplicationBuilder, publishTarget, webServerResourceBuilder);
#endif
    webServerResourceBuilder.WithReference(webServerResourceBuilder);
#endif
    AppHostProjects appHostProjects = new()
    {
#if api
      ApiServerResourceBuilder = apiServerResourceBuilder,
#endif
#if grpc
      GrpcServerResourceBuilder = grpcServerResourceBuilder,
#endif
#if web
      WebServerResourceBuilder = webServerResourceBuilder,
      DevToolsHostResourceBuilder = devToolsHostResourceBuilder,
#endif
    };
#if yarp
    IngressResource.Add(distributedApplicationBuilder, publishTarget, appHostProjects);
#else
#if web
    WebServerResource.PublishAsContainerAppsEdge(publishTarget, webServerResourceBuilder);
#endif
#endif
    AcaNeonCompute.ApplyTo(publishTarget, appHostProjects);
    SecondaryOtlpExport.Forward(distributedApplicationBuilder);
    distributedApplicationBuilder.Build().Run();
  }
}
