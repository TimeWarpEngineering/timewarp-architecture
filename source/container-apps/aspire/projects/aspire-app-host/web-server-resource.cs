#region Purpose
// Web.Server project-resource wiring that needs no other resource: run-mode exposure, the app's
// DevTools host (the State inspector web-server exports to), the published Entra parameters, the
// mock-authentication opt-in, and its public exposure on Azure Container Apps when there is no YARP ingress.
#endregion

#region Design
// TimeWarp.State DevTools (task 597): the State inspector is the TimeWarp.DevTools.State plugin in
// the app's own DevTools host (web/projects/dev-tools-host). AddTimeWarpDevTools (package
// TimeWarp.DevTools.Hosting) adds that host as the timewarp-dev-tools project resource, the package
// default, with one http endpoint Aspire allocates, Development environment, the "TimeWarp DevTools"
// dashboard link, and no manifest entry. PointAtDevToolsHost sets TIMEWARP_STATE_DEVTOOLS_ENDPOINT on
// web-server to the host's http endpoint and makes web-server wait for the host; web-server
// (Development only) exports its State action spans and manifest there. Server-side stores
// (prerender, InteractiveServer) export from web-server. Browser (WASM) stores export from web-spa
// (Debug builds, Development), which reads the same origin from web-server's
// /_timewarp/state-devtools route, to the plugin's POST /ingest/spans. That route allows only listed
// CORS origins: PointAtDevToolsHost puts web-server's https and http endpoints in
// TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS on the host, and with yarp on the run-mode ingress block adds
// the ingress origins through TimeWarp__State__DevTools__CorsOrigins, because the browser loads the
// SPA from there. The plugin unions both. The variable names are the State packages' contract
// (TimeWarpStateDevToolsExport.EndpointEnvironmentVariable, DevToolsIngestCors.OriginsEnvironmentVariable);
// the AppHost references neither package, so they are literals in constants.cs.
// Everything sits in the IsRunMode block, and AddTimeWarpDevTools adds nothing in publish mode:
// compose/kubernetes/aca publish suites assert neither the resource nor the variables appear. Inside
// the web block: no web-server, no TimeWarp.State app to inspect. The path overload is used because
// this AppHost has no Projects.* types (constants.cs).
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
// adds its origins to the DevTools host's CORS list.
// PointAtDevToolsHost: only the endpoints web-server declares (its launch profile) are listed, so a
// missing https endpoint leaves no dangling reference. WaitFor takes the host as IResource because
// web-server waits on the State inspector, not on any one resource type.
// PublishAsContainerAppsEdge: ContainerAppPublicHost is null outside aca/aca-neon, which also
// covers run mode (PublishTarget reads Publish:Target in publish mode only).
// AddPublishedEntraSettings: published Entra settings are parameters, never literals. Defaults keep
// Microsoft 365 unwired. This block runs for every publish target, not only Azure Container Apps.
// A non-empty entra-client-id wires Microsoft 365; there is no separate enable parameter, and the
// AppHost writes no SignInOptions keys (web-server refuses them at boot).
// The value overload of AddParameter ignores configuration. Read each setting before declaring
// the parameter. Aspire 17 appends saved deployment state as a JSON stream after command-line
// and environment configuration. Skip that provider for these four settings so a previous publish
// cannot replace the current tenant or credential, or re-enable sign-in after settings are removed.
// Azure requires a non-empty secret even when sign-in is off. Files-only publish needs no
// credential. dev deploy refuses the placeholder when a client id enables sign-in. Production skips user secrets, so dev deploy forwards the
// AppHost settings in the child environment. entra-client-id and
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
  internal static IResourceBuilder<DotnetProjectResource>? Configure
  (
    IDistributedApplicationBuilder distributedApplicationBuilder,
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder
  )
  {
    IResourceBuilder<DotnetProjectResource>? devToolsHostResourceBuilder = AddRunModeTooling(distributedApplicationBuilder, webServerResourceBuilder);
    AddPublishedEntraSettings(distributedApplicationBuilder, webServerResourceBuilder);
    ForwardMockAuthenticationOptIn(distributedApplicationBuilder, webServerResourceBuilder);
    return devToolsHostResourceBuilder;
  }

  private static IResourceBuilder<DotnetProjectResource>? AddRunModeTooling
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

    IResourceBuilder<DotnetProjectResource> devToolsHostResourceBuilder = distributedApplicationBuilder.AddTimeWarpDevTools(DevToolsHostProjectPath);
    PointAtDevToolsHost(distributedApplicationBuilder, webServerResourceBuilder, devToolsHostResourceBuilder);
    return devToolsHostResourceBuilder;
  }

  private static void PointAtDevToolsHost
  (
    IDistributedApplicationBuilder distributedApplicationBuilder,
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder,
    IResourceBuilder<DotnetProjectResource> devToolsHostResourceBuilder
  )
  {
    ReferenceExpressionBuilder webServerOriginsReferenceExpressionBuilder = new();
    foreach (string endpointName in (string[])["https", "http"])
    {
      EndpointReference webServerEndpointReference = webServerResourceBuilder.GetEndpoint(endpointName);
      if (!webServerEndpointReference.Exists)
      {
        continue;
      }

      if (!webServerOriginsReferenceExpressionBuilder.IsEmpty)
      {
        webServerOriginsReferenceExpressionBuilder.AppendLiteral(",");
      }

      webServerOriginsReferenceExpressionBuilder.AppendValueProvider(webServerEndpointReference);
    }

    if (!webServerOriginsReferenceExpressionBuilder.IsEmpty)
    {
      devToolsHostResourceBuilder.WithEnvironment(StateDevToolsWebServerCorsOriginsEnvironmentVariable, webServerOriginsReferenceExpressionBuilder.Build());
    }

    webServerResourceBuilder
      .WithEnvironment(StateDevToolsEndpointEnvironmentVariable, devToolsHostResourceBuilder.GetEndpoint(TimeWarpDevToolsHosting.UiEndpointName))
      .WaitFor(distributedApplicationBuilder.CreateResourceBuilder<IResource>(devToolsHostResourceBuilder.Resource));
  }

  internal static void AddPasskeyHost
  (
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder,
    IResourceBuilder<ParameterResource>? publicHostResourceBuilder,
    int legacyIndex
  )
  {
    IDistributedApplicationBuilder distributedApplicationBuilder = webServerResourceBuilder.ApplicationBuilder;
    string rpId = PublishParameter.Read(distributedApplicationBuilder, PasskeyRpIdParameterName);
    string origins = PublishParameter.Read(distributedApplicationBuilder, PasskeyOriginsParameterName);
    if (rpId.Length == 0 && origins.Length == 0)
    {
      if (publicHostResourceBuilder is not null) webServerResourceBuilder.WithEnvironment($"WebAuthnOptions__AllowedRpIds__{legacyIndex}", publicHostResourceBuilder);
      return;
    }

    string host = PublishParameter.Read(distributedApplicationBuilder, PasskeyRpHostParameterName).Trim();
    if (PasskeyDomain.Problem(host, rpId, origins) is { } problem) throw new InvalidOperationException(problem);
    webServerResourceBuilder.WithEnvironment("WebAuthnOptions__Sites__0__Host", publicHostResourceBuilder!)
      .WithEnvironment("WebAuthnOptions__Sites__0__RpId", distributedApplicationBuilder.AddParameter(PasskeyRpIdParameterName, rpId, publishValueAsDefault: true));
    if (origins.Length > 0)
    {
      webServerResourceBuilder.WithEnvironment("WebAuthnOptions__Sites__0__Origins", distributedApplicationBuilder.AddParameter(PasskeyOriginsParameterName, origins, publishValueAsDefault: true));
    }
  }

  internal static void PublishAsContainerAppsEdge
  (
    PublishTarget publishTarget,
    IResourceBuilder<DotnetProjectResource> webServerResourceBuilder
  )
  {
    IDistributedApplicationBuilder distributedApplicationBuilder = webServerResourceBuilder.ApplicationBuilder;
    if (!distributedApplicationBuilder.ExecutionContext.IsPublishMode) return;

    string? host = PublishParameter.Read(distributedApplicationBuilder, PasskeyRpHostParameterName).Trim();
    bool azure = publishTarget.ContainerAppsResourceBuilder is not null;
    if (azure) host = AcaHost.Parse(host);
    IResourceBuilder<ParameterResource>? hostParameterResourceBuilder = string.IsNullOrEmpty(host) || host == "localhost"
      ? null : distributedApplicationBuilder.AddParameter(PasskeyRpHostParameterName, host, publishValueAsDefault: true);
    AddPasskeyHost(webServerResourceBuilder, hostParameterResourceBuilder, azure ? 1 : 0);
    if (publishTarget.ContainerAppPublicHost(WebServerProjectResourceName) is not { } webServerHostReferenceExpression) return;

    webServerResourceBuilder
      .WithExternalHttpEndpoints()
      .WithEnvironment("WebAuthnOptions__AllowedRpIds__0", webServerHostReferenceExpression);

    if (hostParameterResourceBuilder is not null)
    {
      IResourceBuilder<ParameterResource> certificateParameterResourceBuilder = distributedApplicationBuilder.AddParameter(ManagedCertificateParameterName, AcaHost.CertificateName(host!), publishValueAsDefault: true);
      webServerResourceBuilder.PublishAsAzureContainerApp((_, containerApp) => containerApp.ConfigureCustomDomain(hostParameterResourceBuilder, certificateParameterResourceBuilder));
    }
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
    string Setting(string name, string fallback = "") => PublishParameter.Read(distributedApplicationBuilder, name, fallback);

    string clientId = Setting(EntraClientIdParameterName);
    string entraClientSecret = Setting(EntraClientSecretParameterName, unsetEntraClientSecret);

    webServerResourceBuilder
      .WithEnvironment("Authentication__Entra__TenantId", distributedApplicationBuilder.AddParameter(EntraTenantIdParameterName, Setting(EntraTenantIdParameterName, "organizations"), publishValueAsDefault: true))
      .WithEnvironment("Authentication__Entra__ClientId", distributedApplicationBuilder.AddParameter(EntraClientIdParameterName, clientId, publishValueAsDefault: true).AsOptional())
      .WithEnvironment("Authentication__Entra__ClientSecret", distributedApplicationBuilder.AddParameter(EntraClientSecretParameterName, entraClientSecret, secret: true))
      .WithEnvironment("Authentication__Entra__PublicOrigin", distributedApplicationBuilder.AddParameter(EntraPublicOriginParameterName, Setting(EntraPublicOriginParameterName), publishValueAsDefault: true).AsOptional());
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
