#region Purpose
// The YARP ingress: the yarp project with pinned ports in run mode, or the AddYarp image with its
// per-target exposure and generated web routes in publish mode.
#endregion

#region Design
// YARP literal /api routes owned by Web.Server beat the Api.Server catch-all by route precedence, not declaration order.
// The Web.Server /api carve-outs are GENERATED, not hand-maintained: IngressRoutePrefixGenerator emits
// WebServerApiRoutePrefixes.All from the hosted web-contracts ApiRoute templates (outer ApiEndpoint + nested
// Query/Command route, minus ClientOnlyContract), collapsed to top-level api/<segment> prefixes; the loop below turns
// each into a /api/<segment>/{**catch-all} route. A new hosted web /api segment therefore appears in the ingress with
// no edit here, and a contract that stops being hosted (ClientOnlyContract) drops out automatically — the drift that
// shipped /api/identity and /api/Roles unreachable is now impossible. TWA0017/TWA0018 fail the build on a
// prefix that would shadow another server's route space or that cannot be collapsed to a top-level segment.
// exact /api and /api/ are hand-pinned to Web.Server for the tip discovery alias (web rewrites bare
// /api → /api/tip). Bare `api` cannot be a generated prefix (TWA0018); only the exact paths are pinned so
// /api/{**catch-all} still reaches Api.Server for non-web segments.
// Historical note: /api/signin-token was retired as a hosted endpoint and so is absent from the
// generated set by construction, not by a hand-removed line.
// Ingress:Port (https) / Ingress:HttpPort (http) pin the YARP host ports so external clients, E2E
// tests, and reverse proxies get stable ingress URLs. Development pins https 63610 / http 63620
// (appsettings.Development.json), the same ports as the yarp project's launch profile. Run mode
// hosts that project, so the pins and the profile are one process; do not also dotnet-run the yarp
// project beside dev run. The *.timewarp.work share path targets the http
// endpoint 63620, which run mode binds in-process so Caddy's X-Forwarded-Proto reaches the
// trusted-proxy middleware.
// The pins are the only port source in run mode: the run-mode yarp endpoints take the
// pin or, when it does not parse, no port, overriding the launch profile's applicationUrl. Closed-box
// test AppHosts clear both (`--Ingress:Port=` `--Ingress:HttpPort=`, via the tests' ClosedBoxAppHost
// helper) so they never bind the `dev run` ports and never reach a running dev instance. With no
// http pin the http endpoint stays proxied on a dynamic port; the in-process http binding (and
// with it Caddy's X-Forwarded-Proto) is a `dev run` behaviour, and the ingress smoke drives the
// forwarded headers itself from a loopback (trusted) client.
// Randomized ports drop both pins. `aspire run --isolated` / `aspire start --isolated` sets
// DcpPublisher__RandomizePorts=true (Aspire.Hosting.Testing defaults it to true as well). Under it
// DCP (17.0.2 DcpExecutor.TryGetEffectiveFixedPublicPort) replaces the pin only on a proxied
// endpoint; the pinned http endpoint is proxyless, so it kept 63620 and the yarp process aborted
// with AddressInUseException beside a running `dev run` (task 582). With randomization on, the http
// endpoint stays proxied on a dynamic port like the closed-box path. Caddy's *.timewarp.work chain
// targets the `dev run` instance on 63620, never an isolated one, so the in-process bind is not
// needed there.
// Ingress:PublicUrl (unset by default; personal value belongs in user secrets, never committed —
// this repo dogfoods as the template) adds a "public" display URL on the ingress resource so the
// dashboard links to the externally shared hostname (e.g. https://arch.timewarp.work).
// Authentication:Entra:PublicOrigin is Web.Server config and is not copied from Ingress:PublicUrl.
// The dashboard display URL and the OIDC callback origin can differ (https://localhost:63610 vs
// the shared hostname); auto-copying would break one of those paths. Set PublicOrigin explicitly
// on Web.Server for any proxied Entra deployment.
// Public-host forwarding: YARP sends the DESTINATION host as Host on every
// route (its default) and the Web.Server routes chain WithTransformXForwarded(Set), which OVERWRITES
// X-Forwarded-Proto and X-Forwarded-Host with Request.Scheme and Request.Host. Run mode executes the
// yarp project, whose UseTrustedProxyForwardedHeaders applies those two headers only from a trusted
// proxy (loopback by default — Caddy on this machine) before that Set, so Web.Server reads the
// client-facing scheme and host. A peer that is not a trusted proxy cannot inject either header.
// Publish mode keeps the AddYarp image, which has no such middleware. Behind a TLS-terminating
// edge (ACA managed ingress, a Kubernetes controller) it may forward http; set SiteMetadata:BaseUrl
// and PublicOrigin on Web.Server there (not verified on ACA). One rule on every target:
// a public Host on the web hop breaks Azure Container Apps, whose internal ingress routes
// app-to-app traffic by Host. Web.Server's per-request WebAuthn RP-ID selection reads the public
// host from X-Forwarded-Host (HttpRequestHostAccessor only — no UseForwardedHeaders, which would also
// rewrite scheme and remote IP). The forwarded host only SELECTS among pre-approved RP IDs
// (WebAuthnOptions.AllowedRpIds), so a forged value can never mint a credential for an RP ID the
// operator did not approve; where web-server is directly reachable (run mode) a client can send its
// own X-Forwarded-Host exactly as it can send its own Host, and selection-only is what makes both
// safe — full argument in HttpRequestHostAccessor's Design region. Applied to Web.Server routes
// only; the api/grpc backends do no host-based selection and keep YARP's defaults.
// a deployed target's public host is on WebAuthnOptions:AllowedRpIds. Azure Container
// Apps uses ingress.<environment default domain> (GetOutput of
// AZURE_CONTAINER_APPS_ENVIRONMENT_DEFAULT_DOMAIN, not the ingress endpoint, so web-server and
// ingress do not cycle). Compose and Kubernetes serve localhost, already allowed. Without the yarp
// flag the template leaves this file out; WebServerResource allows web-server.<domain>.
// On ACA the optional passkey-rp-host adds a passkey host and binds the same subdomain and
// managed certificate to ingress. ACA rejects localhost and root domains. Other publish targets
// omit localhost. dev deploy copies the user secret into the aspire environment.
// Run mode does not emit passkey-rp-host (AddPublishedImage is the only reader). A public name in
// front of `dev run` is Ingress:PublicUrl alone (task 629): AddRunModeProject gives web-server that
// URL's host as WebAuthnOptions:AllowedRpIds:0, which the binder appends to the ["localhost"]
// default, so localhost stays allowed. A localhost, IP-literal or unparsable value adds nothing
// (WebAuthnOptionsValidator rejects an IP, so only a DNS host name is passed; dev-cli's
// PublicUrlPreflight.PasskeyHost applies the same check). A web-server
// user secret at AllowedRpIds:0 is replaced by it (environment beats user secrets); a second
// extra host goes at index 1. The readme section "Put a public name in front of `dev run`" is the
// operator's page for this; PasskeyHostDefaults (web contracts) prints the same setting.
// Guarded by aspire-tests/ingress-smoke-tests.cs: request-level smokes
// through the ingress with a foreign Host on a web route. A loopback client is a trusted proxy, so
// its X-Forwarded-Host is honored; the untrusted-peer case is the standalone yarp suite.
// Ingress readiness: the yarp resource carries WithHttpHealthCheck so "Healthy"
// means the http endpoint answered, not merely that the process or container started.
// Probe path: IngressPaths.WebServerAlivePath, a literal ingress route (outranks the web
// catch-all) rewritten to web-server's /alive. Healthy still means "YARP routed a request to a live
// web-server", but a probe no longer prerenders the SPA shell (probing "/" every 30s created a
// TimeWarp.State prerender store per probe). web-server maps /alive in every environment; see
// MapDefaultEndpoints' Design region for why that exposure is safe. WithHttpHealthCheck emits no
// probe into publish output (no EndpointProbeAnnotation; Compose, Kubernetes and ACA emit none), so
// only the AppHost process ever runs it. Guarded by aspire-tests IngressHealthCheck_Given_.
// AddYarp registers no health check of its own; see the inline note at the call site.
// Ingress port: ingress-port is the Compose host port and the port `dev open` uses on
// every target (the kind port-forward included), so one number per app. Like the 288 parameters it
// has no value in code — appsettings.json commits it (the template's ingressPort symbol, a dotnet new
// port generator scoped to "ingress-port": ", gives each generated app its own). Unlike them it keeps publishValueAsDefault so
// the published .env carries the port, and that overload needs the value at declaration time, so
// IngressResource reads Parameters:ingress-port from configuration (env and user secrets still override)
// instead of a literal; a missing value fails publish rather than falling back to a shared port.
// dev-cli-tests checks the committed value is a port and that the AppHost declares no literal.
// Ingress decision — option (a): the cluster's ingress controller
// forwards ALL traffic to the YARP ingress, which keeps the per-service routing described above. Chosen over
// (b), per-service controller routes from WebServerApiRoutePrefixes, because (b) would fork the
// routing table into a second implementation per target and lose YARP's X-Forwarded-Host overwrite
// and /grpc prefix strip, which controller annotations express differently per vendor; with (a) the
// routes are identical in run mode, Compose and Kubernetes. The chart carries one networking.k8s.io
// Ingress (cluster-ingress) whose default backend is YARP's http endpoint (TLS terminates at the
// controller) and whose class is the ingress-class parameter (default nginx). The controller itself
// is cluster infrastructure and is NOT installed by this chart (an app chart that installs a
// cluster-scoped controller collides with every other release); install one per cluster.
// Add: Host-port pins are run-mode only: published, the ingress-port parameter owns the host port
// and a pinned endpoint port would emit an invalid host:host:container mapping.
// AddRunModeProject: run mode executes the yarp project so UseTrustedProxyForwardedHeaders is the
// process behind the pinned http port. Publish mode keeps the AddYarp image so Compose, Kubernetes
// and ACA manifests stay on that image. DisableForwardedHeaders stops Aspire injecting
// ASPNETCORE_FORWARDEDHEADERS_ENABLED, which trusts every peer and does not honor X-Forwarded-Host.
// AddRunModeProject: The launch profile's applicationUrl also carries 63610/63620. Overwrite its
// ports with the pins so configuration is the only source: an unset pin means Aspire assigns the
// port.
// AddRunModeProject: Bind the pinned http port in-process. A DCP hop in front of it can replace
// X-Forwarded-Proto with the scheme that hop saw (plain http) and drop Caddy's https before
// UseTrustedProxyForwardedHeaders runs.
// AddRunModeProject: Display text IS the URL: a friendly label renders INSTEAD of the address in
// the dashboard's URL column, hiding the hostname the link exists to surface.
// AddPublishedImage: published, the ingress is the ONLY service with a host port, pinned to the
// ingress-port .env parameter (Compose would otherwise pick a random host port).
// AddPublishedImage: ingress decision (a): the cluster's ingress controller forwards everything to
// the YARP ingress, which keeps doing the per-service routing below. The Ingress resource's default
// backend is YARP's http endpoint (TLS terminates at the controller); the class is a parameter
// because the controller belongs to the cluster, not to this chart.
// AddPublishedImage: the ingress is the ONLY external container app (ACA's managed HTTPS ingress
// with a public FQDN); web-server, api-server and grpc-server keep internal-only ingress.
// AddPublishedImage: Compose (the default target). The value is the committed
// Parameters:ingress-port, read here only because publishValueAsDefault needs it at declaration
// time to write it into the .env.
// AddPublishedImage: Display text IS the URL: a friendly label ("public") renders INSTEAD of the
// address in the dashboard's URL column, hiding the very hostname the link exists to surface.
// Routes live in the yarp project's Development configuration (the same Set transform
// and http://_http.web-server cluster the publish path builds below). WithReference injects
// services__web-server__* so that address resolves. The http health check probes the WebAliveRoute
// (IngressPaths.WebServerAlivePath -> web-server /alive), not the SPA shell; with web excluded that
// route does not exist, so neither does the check.
// AddRunModeProject: the browser loads the SPA from the ingress, so the WASM exporter's span posts
// carry the ingress origin. WebServerResource lists only web-server's own endpoints; add the
// ingress https and http origins (and the public display URL when set) to the DevTools host's CORS
// list. projects.DevToolsHost is always set here (run mode, web on).
// ConfigureRoutes: the ingress forwards web routes over the HTTP endpoint. TLS terminates at the
// ingress edge (and at Caddy on the public chain), not on this hop. Forwarding the original Host
// on an https hop validated Web.Server's localhost dev cert against the public hostname and
// returned 502. ForwardPublicHost sends the destination host instead and keeps the plain HTTP hop
// on run, Compose, and Kubernetes. api/grpc routes stay on their default (https) endpoints. Under Publish:Target=aca the
// same named-endpoint address resolves to the https internal ingress (Aspire's https upgrade),
// which works: Host is the destination (ACA routes and validates TLS by it) and the public host
// travels in X-Forwarded-Host. No aca-specific web route. NOTE (13.4.6):
// YarpCluster(EndpointReference) still emits the service-level address "https+http://web-server",
// which service discovery resolves https-first — reintroducing the mismatch. The explicit
// named-endpoint service-discovery address pins the scheme AND the endpoint:
// http://_http.web-server resolves ONLY services__web-server__http__0. The web routes below target
// the named-endpoint cluster (http://_http.web-server), which is NOT a resource reference — this
// explicit reference keeps the services__web-server__* env injected so the ingress can resolve that
// address. The browser's public host must be an allowed passkey RP ID on the first deploy. ACA's
// FQDN is ingress.<environment domain>. Referencing the ingress endpoint would cycle web-server and
// ingress; both sides reference the environment instead. localhost is already in the C# default, so
// compose and kubernetes add a host only for a custom domain.
// Public output on Aspire.Hosting.Azure.AppContainers 13.6.4. ingress.<domain> does
// not reference the ingress endpoint (that would cycle web-server and ingress).
// Readiness, not liveness: WITHOUT a health check the ingress reports Healthy the
// moment DCP reports the YARP container Running, which is strictly weaker than "serves traffic" —
// the DCP host-side proxy already accepts connections while Kestrel inside the container is still
// starting, so a request issued in that window gets an immediate connection EOF
// (HttpRequestException / "The response ended prematurely"), not an HTTP status. Measured gap: up
// to ~810ms after WaitForResourceHealthyAsync("ingress") returned. Every Aspire.Hosting.Testing
// suite that waits for "ingress" then sends a request raced that window. This HTTP check probes the
// SAME host-side endpoint URL those tests use, so Healthy now means "the proxy is wired AND YARP
// routed a request to a live web-server". Path: IngressPaths.WebServerAlivePath, the literal health
// route added below, rewritten to web-server's /alive — mapped in every environment and cheap,
// unlike "/" (the SPA shell, a full prerender per probe) or "/health" (Development-only).
// Web-gated: with web excluded there is no web-server, so the route and check are not emitted.
// AppHost health checks run only while the AppHost runs the app (local dev + testing); publish mode
// emits a manifest and never executes them, so deployments are unaffected.
// ConfigureRoutes: Web.Server owns these top-level /api prefixes. WebServerApiRoutePrefixes.All
// is generated from the web-contracts ApiRoute templates. Each literal segment
// outranks the Api.Server catch-all above, so they win regardless of order. ForwardPublicHost: Host
// stays the destination; X-Forwarded-Host is SET (client value dropped) to the browser's public
// host, which HttpRequestHostAccessor reads for passkey RP-ID selection against the allowlist.
// Web.Server routes ONLY — the api/grpc backends keep YARP's defaults.
// ConfigureRoutes takes AppHostProjects only when api or grpc is on. The web routes target the
// named http cluster and do not read that project, so with both flags off the parameter is unused.
// Tip discovery alias: exact bare /api → web so UseTipDiscoveryAlias can rewrite to
// /api/tip. Without this, /api hits the Api.Server catch-all above. Not generated (TWA0018 forbids
// bare `api` as a contracts prefix). One route: it also matches /api/, and a second "/api/" route
// tied with it and raised a 500 AmbiguousMatchException.
// Public readiness: the OpenAPI document advertises GET /api/health on this origin.
// Ingress health route: the literal probe path outranks the catch-all below and is
// rewritten to web-server's liveness endpoint. Mirrors the Development WebAliveRoute.
// The SPA's gRPC-Web client targets the ingress origin plus this prefix.
// Catch-all to Web.Server (SPA + everything not owned above): same public-host
// forwarding as the literal /api routes so RP-ID selection sees the public host.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal static class IngressResource
{
  internal static void Add(IDistributedApplicationBuilder distributedApplicationBuilder, PublishTarget publishTarget, AppHostProjects appHostProjects)
  {
    bool isRunMode = distributedApplicationBuilder.ExecutionContext.IsRunMode;
    bool randomizePorts = bool.TryParse(distributedApplicationBuilder.Configuration[RandomizePortsConfigurationKey], out bool randomize) && randomize;
    bool pinPorts = isRunMode && !randomizePorts;
    IngressPins ingressPins = new
    (
      pinPorts && int.TryParse(distributedApplicationBuilder.Configuration["Ingress:Port"], out int httpsPort) ? httpsPort : null,
      pinPorts && int.TryParse(distributedApplicationBuilder.Configuration["Ingress:HttpPort"], out int httpPort) ? httpPort : null,
      distributedApplicationBuilder.Configuration["Ingress:PublicUrl"]
    );

    if (isRunMode)
    {
      AddRunModeProject(distributedApplicationBuilder, appHostProjects, ingressPins);
    }
    else
    {
      AddPublishedImage(distributedApplicationBuilder, publishTarget, appHostProjects, ingressPins);
    }
  }

  private static void AddRunModeProject(IDistributedApplicationBuilder distributedApplicationBuilder, AppHostProjects appHostProjects, IngressPins ingressPins)
  {
    IResourceBuilder<DotnetProjectResource> yarpProjectResourceBuilder = distributedApplicationBuilder
      .AddDotnetProject(YarpResourceName, YarpProjectPath, projectResourceOptions => projectResourceOptions.LaunchProfileName = "Yarp")
      .DisableForwardedHeaders();

    yarpProjectResourceBuilder = yarpProjectResourceBuilder.WithEndpoint("https", endpointAnnotation => endpointAnnotation.Port = ingressPins.HttpsPort);

    if (ingressPins.HttpPort is not null)
    {
      yarpProjectResourceBuilder = yarpProjectResourceBuilder.WithEndpoint
      (
        "http",
        endpointAnnotation =>
        {
          endpointAnnotation.Port = ingressPins.HttpPort.Value;
          endpointAnnotation.IsProxied = false;
        }
      );
    }
    else
    {
      yarpProjectResourceBuilder = yarpProjectResourceBuilder.WithEndpoint("http", endpointAnnotation => endpointAnnotation.Port = null);
    }

    if (!string.IsNullOrWhiteSpace(ingressPins.PublicUrl))
    {
      yarpProjectResourceBuilder = yarpProjectResourceBuilder.WithUrl(ingressPins.PublicUrl, ingressPins.PublicUrl);
    }

#if api
    yarpProjectResourceBuilder = yarpProjectResourceBuilder.WithReference(appHostProjects.ApiServerResourceBuilder);
#endif
#if grpc
    yarpProjectResourceBuilder = yarpProjectResourceBuilder.WithReference(appHostProjects.GrpcServerResourceBuilder);
#endif
#if web
    yarpProjectResourceBuilder = yarpProjectResourceBuilder.WithReference(appHostProjects.WebServerResourceBuilder);
    yarpProjectResourceBuilder = yarpProjectResourceBuilder.WithHttpHealthCheck(global::TimeWarp.Foundation.Configuration.IngressPaths.WebServerAlivePath, endpointName: "http");

    if (PublicPasskeyHost(ingressPins.PublicUrl) is { } publicPasskeyHost)
    {
      appHostProjects.WebServerResourceBuilder.WithEnvironment(PublicPasskeyHostEnvironmentVariable, publicPasskeyHost);
    }

    if (appHostProjects.DevToolsHostResourceBuilder is not null)
    {
      ReferenceExpression ingressOriginsReferenceExpression = string.IsNullOrWhiteSpace(ingressPins.PublicUrl)
        ? ReferenceExpression.Create($"{yarpProjectResourceBuilder.GetEndpoint("https")},{yarpProjectResourceBuilder.GetEndpoint("http")}")
        : ReferenceExpression.Create($"{yarpProjectResourceBuilder.GetEndpoint("https")},{yarpProjectResourceBuilder.GetEndpoint("http")},{ingressPins.PublicUrl}");
      appHostProjects.DevToolsHostResourceBuilder.WithEnvironment(StateDevToolsCorsOriginsEnvironmentVariable, ingressOriginsReferenceExpression);
    }
#endif
  }

  private static void AddPublishedImage
  (
    IDistributedApplicationBuilder distributedApplicationBuilder,
    PublishTarget publishTarget,
    AppHostProjects appHostProjects,
    IngressPins ingressPins
  )
  {
    IResourceBuilder<YarpResource> yarpResourceBuilder = distributedApplicationBuilder.AddYarp(YarpResourceName);

    string? host = PublishParameter.Read(distributedApplicationBuilder, PasskeyRpHostParameterName).Trim();
    if (publishTarget.ContainerAppsResourceBuilder is not null)
    {
      host = AcaHost.Parse(host);
    }

    IResourceBuilder<ParameterResource>? hostParameterResourceBuilder = string.IsNullOrWhiteSpace(host) || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
      ? null : distributedApplicationBuilder.AddParameter(PasskeyRpHostParameterName, host, publishValueAsDefault: true);

    if (publishTarget.KubernetesResourceBuilder is not null)
    {
      yarpResourceBuilder = yarpResourceBuilder.WithExternalHttpEndpoints();
      publishTarget.KubernetesResourceBuilder.AddIngress(KubernetesIngressResourceName)
        .WithIngressClass(distributedApplicationBuilder.AddParameter(IngressClassParameterName, "nginx", publishValueAsDefault: true))
        .WithDefaultBackend(yarpResourceBuilder.GetEndpoint("http"));
    }
    else if (publishTarget.ContainerAppsResourceBuilder is not null)
    {
      yarpResourceBuilder = yarpResourceBuilder.WithExternalHttpEndpoints();
      if (hostParameterResourceBuilder is not null || publishTarget.IsContainerAppsNeon)
      {
        IResourceBuilder<ParameterResource>? certificateParameterResourceBuilder = hostParameterResourceBuilder is null ? null
          : distributedApplicationBuilder.AddParameter(ManagedCertificateParameterName, AcaHost.CertificateName(host!), publishValueAsDefault: true);
        yarpResourceBuilder = yarpResourceBuilder.PublishAsAzureContainerApp((_, containerApp) =>
        {
          if (publishTarget.IsContainerAppsNeon)
          {
            AcaNeonCompute.Apply(containerApp);
          }

          if (hostParameterResourceBuilder is not null)
          {
            containerApp.ConfigureCustomDomain(hostParameterResourceBuilder, certificateParameterResourceBuilder!);
          }
        });
      }
    }
    else
    {
      string ingressPortValue = distributedApplicationBuilder.Configuration[$"Parameters:{IngressPortParameterName}"]
        ?? throw new InvalidOperationException($"Parameters:{IngressPortParameterName} is not set; commit it in the AppHost appsettings.json.");
      IResourceBuilder<ParameterResource> ingressPortResourceBuilder = distributedApplicationBuilder.AddParameter(IngressPortParameterName, ingressPortValue, publishValueAsDefault: true);
      yarpResourceBuilder = yarpResourceBuilder
        .WithExternalHttpEndpoints()
        .PublishAsDockerComposeService((dockerComposeServiceResource, service) =>
          service.Ports = [.. service.Ports.Select(containerPort => $"{ingressPortResourceBuilder.AsEnvironmentPlaceholder(dockerComposeServiceResource)}:{containerPort}")]);
    }

    if (!string.IsNullOrWhiteSpace(ingressPins.PublicUrl))
    {
      yarpResourceBuilder = yarpResourceBuilder.WithUrl(ingressPins.PublicUrl, ingressPins.PublicUrl);
    }

#if web
    if (hostParameterResourceBuilder is not null)
    {
      appHostProjects.WebServerResourceBuilder.WithEnvironment("WebAuthnOptions__AllowedRpIds__0", hostParameterResourceBuilder);
    }

    if (publishTarget.ContainerAppPublicHost(YarpResourceName) is { } ingressHostReferenceExpression)
    {
      string allowedRpIdIndex = hostParameterResourceBuilder is not null ? "1" : "0";
      appHostProjects.WebServerResourceBuilder.WithEnvironment($"WebAuthnOptions__AllowedRpIds__{allowedRpIdIndex}", ingressHostReferenceExpression);
    }

    yarpResourceBuilder = yarpResourceBuilder.WithReference(appHostProjects.WebServerResourceBuilder);

    yarpResourceBuilder = yarpResourceBuilder.WithHttpHealthCheck(global::TimeWarp.Foundation.Configuration.IngressPaths.WebServerAlivePath, endpointName: "http");
#endif
#if (api || grpc)
    yarpResourceBuilder.WithConfiguration(yarpConfigurationBuilder => ConfigureRoutes(yarpConfigurationBuilder, appHostProjects));
#else
    yarpResourceBuilder.WithConfiguration(yarpConfigurationBuilder => ConfigureRoutes(yarpConfigurationBuilder));
#endif
  }

#if (api || grpc)
  private static void ConfigureRoutes(IYarpConfigurationBuilder yarpConfigurationBuilder, AppHostProjects appHostProjects)
#else
  private static void ConfigureRoutes(IYarpConfigurationBuilder yarpConfigurationBuilder)
#endif
  {
#if api
    yarpConfigurationBuilder.AddRoute("/api/{**catch-all}", appHostProjects.ApiServerResourceBuilder);
#endif
#if web
    global::Aspire.Hosting.Yarp.YarpCluster webServerHttpYarpCluster = yarpConfigurationBuilder.AddCluster("web-server-http", "http://_http.web-server");

    static global::Aspire.Hosting.Yarp.YarpRoute ForwardPublicHost(global::Aspire.Hosting.Yarp.YarpRoute yarpRoute) =>
      yarpRoute.WithTransformXForwarded(xHost: global::Yarp.ReverseProxy.Transforms.ForwardedTransformActions.Set);

    foreach (string apiPrefix in global::WebServerApiRoutePrefixes.All)
    {
      ForwardPublicHost(yarpConfigurationBuilder.AddRoute($"/{apiPrefix}/{{**catch-all}}", webServerHttpYarpCluster));
    }

    ForwardPublicHost(yarpConfigurationBuilder.AddRoute(global::TimeWarp.Foundation.Configuration.IngressPaths.TipDiscoveryAliasPath, webServerHttpYarpCluster));
    ForwardPublicHost(yarpConfigurationBuilder.AddRoute(global::TimeWarp.Foundation.Configuration.IngressPaths.WebServerHealthPath, webServerHttpYarpCluster));

    yarpConfigurationBuilder.AddRoute(global::TimeWarp.Foundation.Configuration.IngressPaths.WebServerAlivePath, webServerHttpYarpCluster)
      .WithTransformPathSet(global::TimeWarp.Foundation.Configuration.HealthEndpointPaths.Alive);

#endif
#if grpc
    yarpConfigurationBuilder.AddRoute(global::TimeWarp.Foundation.Configuration.IngressPaths.GrpcPathPrefix + "/{**catch-all}", appHostProjects.GrpcServerResourceBuilder)
      .WithTransformPathRemovePrefix(global::TimeWarp.Foundation.Configuration.IngressPaths.GrpcPathPrefix);
#endif
#if web
    ForwardPublicHost(yarpConfigurationBuilder.AddRoute(webServerHttpYarpCluster));
#endif
  }
#if web

  private static string? PublicPasskeyHost(string? publicUrl)
  {
    if (string.IsNullOrWhiteSpace(publicUrl) || !Uri.TryCreate(publicUrl.Trim(), UriKind.Absolute, out Uri? publicUri))
    {
      return null;
    }

    string host = publicUri.IdnHost;
    return publicUri.HostNameType != UriHostNameType.Dns
      || string.IsNullOrEmpty(host)
      || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
      ? null
      : host;
  }

  private const string PublicPasskeyHostEnvironmentVariable = "WebAuthnOptions__AllowedRpIds__0";
#endif

  private const string RandomizePortsConfigurationKey = "DcpPublisher:RandomizePorts";

  private sealed record IngressPins(int? HttpsPort, int? HttpPort, string? PublicUrl);
}
