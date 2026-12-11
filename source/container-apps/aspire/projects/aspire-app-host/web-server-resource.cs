#region Purpose
// Web.Server project-resource wiring that needs no other resource: run-mode exposure, the State
// DevTools inspector and the app's DevTools host, the published Entra parameters, the mock-authentication opt-in, and its public
// exposure on Azure Container Apps when there is no YARP ingress.
#endregion

#region Design
// TimeWarp.State DevTools: AddTimeWarpStateDevTools (package TimeWarp.State.DevTools.Hosting)
// adds the packaged inspector (TimeWarp.State.DevTools.App, a framework-dependent dll the package targets
// stamp onto this assembly) as the timewarp-devtools executable resource, the package default. The
// dashboard links it as "TimeWarp DevTools". WithTimeWarpStateDevTools
// sets TIMEWARP_STATE_DEVTOOLS_ENDPOINT on web-server and waits for the inspector; web-server
// (Development only) exports its State action spans there. Both calls sit in the IsRunMode block:
// the package already keeps the inspector out of the manifest, and the
// explicit gate keeps publish models from ever resolving the inspector path. compose/kubernetes/aca
// publish suites assert neither the resource nor the variable appears. Inside the web block: no
// web-server, no TimeWarp.State app to inspect. Server-side stores (prerender, InteractiveServer) export
// from web-server. Browser (WASM) stores export from web-spa (Debug builds, Development)
// to the inspector's POST /ingest/spans, which allows only listed CORS origins. WithTimeWarpStateDevTools
// lists web-server's endpoints; with yarp on, the run-mode ingress block adds the ingress origins through
// TimeWarp__State__DevTools__CorsOrigins on the inspector, because the browser loads the SPA from there.
// Order matters to callers: program.cs calls Configure before the api, grpc and Postgres references,
// so the environment AddEFMigrations snapshots onto ef-tool-web-migrations is the one it always saw.
// Exposure rule. Run mode: web-server is external on every target (the dashboard links
// straight to it). Publish mode with the yarp flag: never external; the ingress is the one public app.
// Publish mode without the yarp flag: external on aca and aca-neon only. ACA's managed ingress is
// the edge there, so a web-only app needs no YARP in front, and the container app is otherwise
// unreachable. Compose and Kubernetes stay without a host port or Ingress (the operator's edge
// proxy, or YARP, is the front door there). On ACA the public host is
// web-server.<environment default domain>, added to WebAuthnOptions:AllowedRpIds from the
// environment output (PublishTarget.ContainerAppPublicHost), the same way the ingress block adds
// ingress.<domain>; referencing web-server's own endpoint would make it reference itself.
// program.cs calls PublishAsContainerAppsEdge in the slot IngressResource.Add takes with yarp on,
// after AddEFMigrations, so ef-tool-web-migrations does not copy the RP-ID variable.
// AddRunModeTooling: External in run mode here (dashboard links straight to Web.Server). Published,
// the ingress is the single host-exposed service; an external web-server would publish its own host
// port. The one published exception is aca/aca-neon without the yarp flag
// (PublishAsContainerAppsEdge). AddRunModeTooling returns null in publish mode; the ingress block
// adds its origins to the inspector's CORS list.
// AddRunModeTooling: the packaged TimeWarp.State DevTools inspector runs in run mode only.
// web-server gets TIMEWARP_STATE_DEVTOOLS_ENDPOINT and waits for the inspector.
// AddRunModeTooling: the app's own DevTools host (web/projects/dev-tools-host, task 595) also runs in
// run mode only. AddTimeWarpDevTools (package TimeWarp.DevTools.Hosting) adds it as the
// timewarp-dev-tools project resource, the package default, with one http endpoint Aspire allocates,
// Development environment, the "TimeWarp DevTools" dashboard link, and no manifest entry. The
// packaged inspector keeps its own name, timewarp-devtools, so the two resources stay distinct; both
// dashboard links read "TimeWarp DevTools" until the inspector is retired. Retiring it waits for
// TimeWarp.DevTools.State (timewarp-dev-tools task 007) to be published and registered in the host.
// Nothing waits on the host and web-server does not reference it: it has no plugin that reads this
// app yet. The path overload is used because this AppHost has no Projects.* types (constants.cs).
// PublishAsContainerAppsEdge: ContainerAppPublicHost is null outside aca/aca-neon, which also
// covers run mode (PublishTarget reads Publish:Target in publish mode only).
// AddPublishedEntraSettings: published Entra settings are parameters, never literals. Defaults keep
// Microsoft 365 unwired. This block runs for every publish target, not only Azure Container Apps.
// A non-empty entra-client-id wires Microsoft 365; there is no separate enable parameter, and the
// AppHost writes no SignInOptions keys (web-server refuses them at boot).
// AddParameter(name, value, secret: true) ignores configuration (its value callback is constant).
// Capture Parameters:entra-client-secret here. When it is unset, use "unused" (not a credential).
// Azure Container Apps rejects an empty container-app secret; the same placeholder keeps the other
// targets' secret non-empty. With a client id set and this placeholder still set, sign-in fails with
// AADSTS invalid_client. aspire deploy runs as Production and does not load user secrets; dev
// deploy copies a set user secret into the process environment. entra-client-id and
// entra-public-origin are empty while Microsoft 365 is unwired, and empty is a valid value for them. Aspire 17
// rejects an empty value for a required parameter, so those two are AsOptional. The others always
// carry a value and stay required.
// AddPublishedEntraSettings: TenantId is the OIDC authority (organizations = any work/school
// tenant), not the trust list. Acceptance is SiteSettings on /Admin/Authentication. A GUID here
// limits OIDC to that tenant.
// ForwardMockAuthenticationOptIn: / dogfood: mock auth is OPT-IN only. Do not force
// Authentication:UseMock=true for every Development AppHost run — that overrode appsettings (false)
// and turned on SPA/BFF mock auth for local passkey dogfood. Forward the flag only when AppHost
// configuration explicitly sets Authentication:UseMock (e.g. aspire-tests:
// Authentication:UseMock=true). Production never needs this injection; env vars still cannot
// enable mock outside Development/Testing (handler/registration fail-closed gates). Run mode only:
// published output must never carry the flag, whatever configuration the publish ran with.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal static class WebServerResource
{
  internal static IResourceBuilder<ExecutableResource>? Configure
  (
    IDistributedApplicationBuilder distributedApplicationBuilder,
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder
  )
  {
    IResourceBuilder<ExecutableResource>? stateDevToolsResourceBuilder = AddRunModeTooling(distributedApplicationBuilder, webServerResourceBuilder);
    AddPublishedEntraSettings(distributedApplicationBuilder, webServerResourceBuilder);
    ForwardMockAuthenticationOptIn(distributedApplicationBuilder, webServerResourceBuilder);
    return stateDevToolsResourceBuilder;
  }

  private static IResourceBuilder<ExecutableResource>? AddRunModeTooling
  (
    IDistributedApplicationBuilder distributedApplicationBuilder,
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder
  )
  {
    if (!distributedApplicationBuilder.ExecutionContext.IsRunMode)
    {
      return null;
    }

    webServerResourceBuilder.WithExternalHttpEndpoints();

    IResourceBuilder<ExecutableResource> stateDevToolsResourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
    webServerResourceBuilder.WithTimeWarpStateDevTools(stateDevToolsResourceBuilder);
    distributedApplicationBuilder.AddTimeWarpDevTools(DevToolsHostProjectPath);
    return stateDevToolsResourceBuilder;
  }

  internal static void PublishAsContainerAppsEdge
  (
    PublishTarget publishTarget,
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder
  )
  {
    if (publishTarget.ContainerAppPublicHost(WebServerProjectResourceName) is not { } webServerHostReferenceExpression)
    {
      return;
    }

    webServerResourceBuilder
      .WithExternalHttpEndpoints()
      .WithEnvironment("WebAuthnOptions__AllowedRpIds__0", webServerHostReferenceExpression);
  }

  private static void AddPublishedEntraSettings
  (
    IDistributedApplicationBuilder distributedApplicationBuilder,
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder
  )
  {
    if (!distributedApplicationBuilder.ExecutionContext.IsPublishMode)
    {
      return;
    }

    const string unsetEntraClientSecret = "unused";
    string? configuredEntraClientSecret = distributedApplicationBuilder.Configuration[$"Parameters:{EntraClientSecretParameterName}"];
    string entraClientSecret = string.IsNullOrWhiteSpace(configuredEntraClientSecret)
      ? unsetEntraClientSecret
      : configuredEntraClientSecret;
    webServerResourceBuilder
      .WithEnvironment("Authentication__Entra__TenantId", distributedApplicationBuilder.AddParameter(EntraTenantIdParameterName, "organizations", publishValueAsDefault: true))
      .WithEnvironment("Authentication__Entra__ClientId", distributedApplicationBuilder.AddParameter(EntraClientIdParameterName, "", publishValueAsDefault: true).AsOptional())
      .WithEnvironment("Authentication__Entra__ClientSecret", distributedApplicationBuilder.AddParameter(EntraClientSecretParameterName, entraClientSecret, secret: true))
      .WithEnvironment("Authentication__Entra__PublicOrigin", distributedApplicationBuilder.AddParameter(EntraPublicOriginParameterName, "", publishValueAsDefault: true).AsOptional());
  }

  private static void ForwardMockAuthenticationOptIn
  (
    IDistributedApplicationBuilder distributedApplicationBuilder,
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder
  )
  {
    string? useMock = distributedApplicationBuilder.Configuration["Authentication:UseMock"];
    if (distributedApplicationBuilder.ExecutionContext.IsRunMode
      && (string.Equals(useMock, "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(useMock, "1", StringComparison.OrdinalIgnoreCase)))
    {
      webServerResourceBuilder.WithEnvironment("Authentication__UseMock", "true");
    }
  }
}
