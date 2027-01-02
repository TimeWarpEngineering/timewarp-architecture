#region Purpose
// Composition root for Web.Server: hosts the Blazor SPA (Server + WebAssembly interactivity), its API endpoints, and the chat hub.
#endregion

#region Design
// ConfigureConfiguration/ConfigureServices/ConfigureMiddleware/ConfigureEndpoints are public
// statics (IAspNetProgram) so integration-test hosts compose the exact production pipeline.
// Cross-cutting registrations delegate to modules (CommonServerModule etc.); the PostgresDbModule
// call is gated by the postgres template feature flag via a preprocessor directive, so a template
// consumer without that flag compiles the call out entirely. When the flag is present the module
// itself still no-ops at runtime if no connection string is configured (see PostgresDbModule).
// Logging is the host ILogger plus AddOpenTelemetry from AddServiceDefaults (same story as
// api-server). Do not bootstrap Serilog: UseSerilog replaces host providers and drops the OTLP
// logging exporter, so structured logs never reach the Aspire dashboard. Startup crash capture is
// a try/catch around host build/run — ILogger after Build, Console.Error before any logger exists.
// The host runs with RunAsync and returns 0 after a clean shutdown (1 when startup throws).
// Reachability is the ASP.NET health checks: ServiceDefaults' live check, and
// AddDbContextCheck<PostgresDbContext> when a Postgres connection is configured.
// Web.Spa services are registered here too — prerendering runs SPA code on the server.
// API surface is generated FastEndpoints from [ApiEndpoint] web-contracts (MVC BaseEndpoint
// removed task 131 F-002). Pipeline order: UseAgentDiscoveryLinks (RFC 8288 Link headers on /,
// before the markdown rewrite so both variants get them; task 575-001) →
// UseMarkdownContentNegotiation (before UseRouting —
// rewrites / → /index.md when Accept prefers text/markdown) →
// UseAgentSearchAdvertisement (after that rewrite, before UseRouting, so / and /index.md
// markdown responses carry the agent: front matter; task 575-003) → UseTipDiscoveryAlias (before
// UseRouting — bare /api → /api/tip for x402 scanners, task 104-020) → UseOpenApiRootAlias
// (before UseRouting — /openapi.json → /openapi/v1.json for MPP payment discovery, task 575-007)
// → UseRouting →
// UseRateLimiter (task 104-015: path-classified GlobalLimiter for principal-register +
// payment-challenge; after routing so rewrites are settled; edge/Cloudflare is outer ring
// only — 104-023) → RoleResolutionFailureMiddleware (task 160: inner of DeveloperExceptionPage,
// before UseAuthentication, maps RoleResolutionFailedException to 503) → UseAuthentication →
// UseAuthorization → UseAntiforgery (Blazor) → UseFastEndpoints → UseScalarApiReference
// (MapOpenApi + Scalar UI; after FE so endpoint metadata is registered). Auth before FE; no FE
// antiforgery for JSON APIs.
// WebBotAuthDirectory (task 575-004) is mapped from ConfigureEndpoints beside the other discovery
// documents. It is an endpoint, not middleware, and it is not a payment route, so it cannot answer 402.
// IncludeAbstractValidators=false — FluentValidationBehavior remains the validation path.
// OpenAPI document: CommonServerModule.AddOpenApi (FastEndpoints.OpenApi, always-on Scalar on web).
// OpenApiAgentReviewerGuide appends the token steps and the AgentTokenOptions lifetime onto
// JWTBearerAuth when that document is built. OpenApiSessionCookieRegistration passes the
// identity-session scheme and cookie name, so cookie routes publish IdentitySessionCookie.
// documentPublicWebRoutes: this host serves /api/health, the /api tip alias, and the SPA
// discovery documents. The OpenAPI note is how an agent learns a missing path is an exclusion.
// documentInfo: WebServerOpenApiTags names every root tag's description and reads contact and
// license from this assembly's repository metadata (task 458-011).
// AllowEmptyRequestDtos=true so FE.OpenApi accepts propertyless request DTOs (identity/profile
// empty Queries already use EmptyRequestBinder at runtime).
// Task 145-009 R2-1: ConfigureServices has an explicit-environment 3-arg overload (Main passes
// builder.Environment.EnvironmentName) plus the IModule-required 2-arg overload, which resolves
// the real environment via ResolveRealEnvironmentName instead of IConfiguration — see that
// overload's own Design region for why (a Production-booted host must not activate mock auth from
// config content alone).
// Registration concerns live in their own types, each with its own Design region:
// WebServerHttpClients (service-discovery named clients, task 312), WebServerAuthentication
// (schemes, policies, permission evaluation, the hosted prerender session state),
// WebServerSettings (validated options), WebServerPaymentServices (TimeWarp.402 demos),
// AgenticCheckoutModule (the checkout store, the UCP and ACP adapters, task 575-008),
// WebServerStateDevTools (server-side span export and the web-spa State manifest post) and BrandEndpoints. ConfigureServices
// keeps the registration order: the hosted session state goes after Web.Spa.Program.ConfigureServices
// because the last AuthenticationStateProvider registration wins.
// Task 335-002: browser (WASM) stores export from Web.Spa.Program.Main. The browser never sees the
// variable, so ConfigureEndpoints maps MapTimeWarpStateDevToolsClientConfig: GET
// /_timewarp/state-devtools returns the inspector origin, 204 when the variable is unset. The package
// maps it in Development only; every other environment has no route. The ingress catch-all reaches it.
// Main: pass the real host environment explicitly — never let the mock-auth gate re-derive it
// from IConfiguration (see ConfigureServices' 3-arg overload Design region).
// ConfigureServices: IModule-required overload (generic callers — e.g. WebApplicationHost<TProgram>
// test harness — cannot pass an explicit environment name through the static-interface contract).
// Resolves the REAL host environment from the not-yet-built serviceCollection (see
// ResolveRealEnvironmentName) rather than IConfiguration — never derived, never spoofable by a
// later-added config source.
// ConfigureServices: Explicit-environment overload. environmentName MUST be the real
// EnvironmentName — Main passes builder.Environment.EnvironmentName directly. This is the sole gate
// input threaded into ConfigureServices(IServiceCollection, IConfiguration, string?)'s fail-closed
// mock-auth check; Web.Spa no longer offers a config-derived fallback (removed — IConfiguration
// content alone must never be able to activate mock auth on a Production-booted host, since
// providers loaded after host creation can set arbitrary key values).
// ConfigureServices: the version a feedback filing records; read from this assembly, never the client.
// ConfigureServices: after the store backend is final — wraps it so an empty store gets its default row on first read.
// ConfigureServices: FluentValidationBehavior (mediator) owns validation — do not auto-wire FE validators.
// ConfigureServices: ApplicationName is web-server (the endpoint assembly). Without
// DisableAutoDiscovery, FE would scan that assembly automatically AND again via Assemblies →
// duplicate routes.
// ConfigureServices: Unique wrapper: AddGeneratedMediator is internal to the emitting assembly, and
// web-server references Web.Spa, so this host calls the public wrapper instead of the generated
// method.
// ResolveRealEnvironmentName: Resolves the REAL ASP.NET Core host environment from a not-yet-built
// serviceCollection. WebApplicationBuilder pre-registers a singleton IHostEnvironment instance
// (builder.Environment) into builder.Services at host-builder-creation time, BEFORE
// ConfigureServices runs and BEFORE Build — that instance is fixed then and is never mutated by
// configuration providers added afterward, unlike
// configuration["ASPNETCORE_ENVIRONMENT"]/["DOTNET_ENVIRONMENT"], which any later config source
// (appsettings, CLI args, env vars processed differently, …) can freely set. Only the
// IModule-required 2-arg ConfigureServices(IServiceCollection, IConfiguration) overload needs this
// — direct callers (Main) pass builder.Environment.EnvironmentName explicitly. Fail-closed: returns
// null (never mock-eligible — see MockAuthenticationDefaults.IsMockEnvironmentAllowed) if the
// descriptor is unexpectedly absent.
// ConfigureMiddleware:
// https://docs.microsoft.com/en-us/aspnet/core/security/cors?view=aspnetcore-6.0 CORS Is not a
// security feature, CORS relaxes security.An API is not safer by allowing CORS. Although sometimes,
// you might want to allow other sites to make cross-origin requests to your app to be functional.
// ConfigureMiddleware: x402 commerce scanners: bare /api → /api/tip before UseRouting so the tip
// FastEndpoint matches; challenge Resource stays /api/tip (TipOptions). Exact path only —
// /api/health and other /api/* routes are untouched. Free/discovery paths never rewrite.
// ConfigureMiddleware: Static assets (including the Blazor WASM framework files) are served
// exclusively by MapStaticAssets in ConfigureEndpoints. Do not add UseBlazorFrameworkFiles or
// UseStaticFiles: UseBlazorFrameworkFiles' MapWhen branch 404s the dynamic
// /_framework/resource-collection.*.js endpoint required by WebAssembly interactivity, and
// UseStaticFiles bypasses the fingerprinted caching headers.
// ConfigureMiddleware: after UseRouting (rewrites settled); before FE so rejected requests never
// reach handlers / PaymentGate. Path-classified GlobalLimiter + structured 429 OnRejected. Edge
// volumetric limits stay outside the app.
// ConfigureMiddleware: inner of UseDeveloperExceptionPage (registered above in Development) so a
// RoleResolutionFailedException from IClaimsTransformation becomes 503, not the Dev page's 500 and
// not cookie Challenge 401. Production has no Dev page; this is the mapper.
// ConfigureMiddleware: Identity session: default cookie scheme. Named entra OIDC is a
// challenge-only scheme and never DefaultScheme. Ceremony endpoints (register/authenticate) are
// anonymous by design (they establish the session); GetCurrentSession reads whatever session
// exists, if any.
// ConfigureMiddleware: Empty request DTOs (propertyless Query/Command + EmptyRequestBinder) are
// first-class; FE.OpenApi otherwise throws when generating /openapi/*.json for those endpoints.
// ConfigureEndpoints: Anonymous on purpose: the OpenAPI health operation says so, and a fallback
// policy must not hide it.
#endregion

namespace TimeWarp.Architecture.Web.Server;

public partial class Program : IAspNetProgram
{
  const string ApiVersion = "v1";
  const string ApiTitle = $"TimeWarp.Architecture Web.Server API {ApiVersion}";

  public static async Task<int> Main(string[] argumentArray)
  {
    Thread.CurrentThread.Name = nameof(Main);

    ILogger<Program>? logger = null;
    try
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(argumentArray);

      ConfigureHostApplicationBuilder(webApplicationBuilder);
      ConfigureConfiguration(webApplicationBuilder.Configuration);
      ConfigureServices(webApplicationBuilder.Services, webApplicationBuilder.Configuration, webApplicationBuilder.Environment.EnvironmentName);

      WebApplication webApplication = webApplicationBuilder.Build();
      MailEndpoints.Validate(webApplication.Services);
      logger = webApplication.Services.GetRequiredService<ILogger<Program>>();
      if (webApplication.Configuration.GetSection("EntraProvisioning").Exists())
      {
        LogObsoleteProvisioning(logger);
      }

      webApplication.MapDefaultEndpoints();

      LogStartingWebHost(logger);
      LogEnvironmentName(logger, webApplication.Environment.EnvironmentName);

      ConfigureMiddleware(webApplication);
      ConfigureEndpoints(webApplication);

      await webApplication.RunAsync().ConfigureAwait(false);
      return 0;
    }
    catch (Exception exception)
    {
      if (logger is not null)
      {
        LogHostTerminatedUnexpectedly(logger, exception);
      }
      else
      {
        await Console.Error.WriteLineAsync($"Host terminated unexpectedly{Environment.NewLine}{exception}").ConfigureAwait(false);
      }

      return 1;
    }
  }

  private static void ConfigureHostApplicationBuilder(IHostApplicationBuilder hostApplicationBuilder)
  {
    hostApplicationBuilder.AddServiceDefaults();
    WebServerStateDevTools.AddExport(hostApplicationBuilder);
  }

  public static void ConfigureConfiguration(ConfigurationManager configurationManager)
  {
    CommonServerModule.ConfigureConfiguration(configurationManager);
  }

  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration) =>
    ConfigureServices(serviceCollection, configuration, ResolveRealEnvironmentName(serviceCollection));

  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration, string? environmentName)
  {
#if (tenancy)
    serviceCollection.AddTenancy();
#endif
    WebServerHttpClients.ConfigureServices(serviceCollection);

    serviceCollection
      .AddRazorComponents()
      .AddInteractiveServerComponents()
      .AddInteractiveWebAssemblyComponents();

    WebServerAuthentication.ConfigureServices(serviceCollection, configuration);

    CommonServerModule.ConfigureServices(serviceCollection, configuration);
    WebServerSettings.ConfigureServices(serviceCollection, configuration);
    InMemoryIdentityStoresModule.ConfigureServices(serviceCollection, configuration);
    serviceCollection.AddScoped<IEntraSignInPolicy, SiteSettingsEntraSignInPolicy>();
    InMemoryProfileStoresModule.ConfigureServices(serviceCollection, configuration);
    InMemoryRoleStoresModule.ConfigureServices(serviceCollection, configuration);
#if postgres
    FeedbackModule.ConfigureServices(serviceCollection, configuration);
#endif
    MailModule.ConfigureServices(serviceCollection, configuration);
    MailCapture.Register(serviceCollection, environmentName);
    serviceCollection.AddSingleton<IUnsubscribeEndpoint, UnsubscribeEndpoint>();
    serviceCollection.AddSingleton<TimeWarp.Architecture.Features.Admin.Mail.Application.MailTestStatus>();
    serviceCollection.AddHttpContextAccessor();
    serviceCollection.AddSingleton<IAppBaseUrlAccessor, HttpAppBaseUrlAccessor>();
    serviceCollection.AddSingleton<IAppVersionAccessor, AssemblyAppVersionAccessor>();
    ConfigurePersistence(serviceCollection, configuration);
    SiteSettingsSeedRegistration.ConfigureServices(serviceCollection);
    DirectoryEndpoints.Register(serviceCollection);
    serviceCollection.AddSingleton<IChatHubService, ChatHubService>();
    serviceCollection.AddSingleton<BrowserLogRateLimiter>();
    CorsPolicy.AnyCorsPolicy.Apply(serviceCollection);
    ConfigureInfrastructure(serviceCollection);
    serviceCollection.AddSignalR();

    serviceCollection.AddHttpContextAccessor();
    serviceCollection.AddScoped<IBrowserSessionService, CookieBrowserSessionService>();
    serviceCollection.AddScoped<IEntraChoiceTicketAccessor, HttpEntraChoiceTicketAccessor>();
    serviceCollection.AddScoped<IAgentCallerContext, AgentCallerContext>();
    serviceCollection.AddScoped<IAgentPermissionScopeSource, AgentCallerPermissionScopeSource>();
    serviceCollection.AddScoped<ICurrentPrincipalAccessor, HttpCurrentPrincipalAccessor>();
    serviceCollection.AddScoped<IRequestHostAccessor, HttpRequestHostAccessor>();
    serviceCollection.AddScoped<IRequestUserAgentAccessor, HttpRequestUserAgentAccessor>();
    serviceCollection.AddScoped<IPaymentHttpContext, HttpPaymentHttpContext>();

    WebServerAuthentication.ConfigurePermissionEvaluation(serviceCollection, configuration);

    WebServerPaymentServices.ConfigureServices(serviceCollection, configuration);
    TimeWarp.Architecture.Features.AgenticCheckout.AgenticCheckoutModule.ConfigureServices(serviceCollection);

    AbuseRateLimitingModule.ConfigureServices(serviceCollection, configuration);

    serviceCollection.AddValidatorsFromAssemblyContaining<TimeWarp.Architecture.Web.Server.IAssemblyMarker>();
    serviceCollection.AddValidatorsFromAssemblyContaining<TimeWarp.Architecture.Web.Contracts.IAssemblyMarker>();

    serviceCollection.AddFastEndpoints(endpointDiscoveryOptions =>
    {
      endpointDiscoveryOptions.IncludeAbstractValidators = false;
      endpointDiscoveryOptions.DisableAutoDiscovery = true;
      endpointDiscoveryOptions.Assemblies =
      [
        typeof(TimeWarp.Architecture.Web.Server.IAssemblyMarker).Assembly
      ];
    });

    serviceCollection.AddResponseCompression
    (
      responseCompressionOptions =>
        responseCompressionOptions.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat
        (
          new[]
          {
            MediaTypeNames.Application.Octet
          }
        )
    );

    Web.Spa.Program.ConfigureServices(serviceCollection, configuration, environmentName);

    AiChatRegistration.ConfigureServices(serviceCollection, configuration);

    serviceCollection.AddSingleton<IAgentSiteSearchCorpus, WebAgentSiteSearchCorpus>();
    serviceCollection.AddSingleton<IAgentSiteSearchService, AgentSiteSearchService>();

    WebServerAuthentication.PreferHostedIdentitySessionState(serviceCollection);

    serviceCollection.AddWebApplicationGeneratedMediator();

    CommonServerModule.AddOpenApi
    (
      serviceCollection,
      ApiVersion,
      ApiTitle,
      OpenApiAgentBearerRegistration.Create(),
      documentPublicWebRoutes: true,
      configureOpenApi: openApiOptions =>
      {
        OpenApiPaymentResponses.Register(openApiOptions);
        OpenApiAgentReviewerGuide.Register(openApiOptions);
      },
      openApiSessionCookie: OpenApiSessionCookieRegistration.Create(),
      excludedWebRoutes: WebServerOpenApiExcludedRoutes.All,
      openApiDocumentInfo: WebServerOpenApiTags.DocumentInfo()
    );
  }

  private static string? ResolveRealEnvironmentName(IServiceCollection serviceCollection) =>
    (serviceCollection.LastOrDefault(static serviceDescriptor => serviceDescriptor.ServiceType == typeof(IHostEnvironment))
      ?.ImplementationInstance as IHostEnvironment)?.EnvironmentName;

  public static void ConfigureMiddleware(WebApplication webApplication)
  {
    CommonServerModule.ConfigureMiddleware(webApplication);

    if (webApplication.Environment.IsDevelopment())
    {
      webApplication.UseCors(CorsPolicy.AnyCorsPolicy.Name);
      webApplication.UseDeveloperExceptionPage();
    }

    webApplication.UseResponseCompression();
#if (tenancy)
    webApplication.UseTenantDocuments();
#endif
    webApplication.UseAgentDiscoveryLinks();
    webApplication.UseMarkdownContentNegotiation();
    webApplication.UseAgentSearchAdvertisement();
    TimeWarp.Architecture.Features.Tip.TipDiscoveryAlias.UseTipDiscoveryAlias(webApplication);
    webApplication.UseOpenApiRootAlias();
    webApplication.UseRouting();

    webApplication.UseRateLimiter();

    webApplication.UseMiddleware<RoleResolutionFailureMiddleware>();
    webApplication.Use(static async (httpContext, nextRequestDelegate) =>
    {
      try
      {
        await nextRequestDelegate(httpContext).ConfigureAwait(false);
      }
      catch (MergedAccountException) when (!httpContext.Response.HasStarted)
      {
        await SharedProblemDetailsHttp.WriteAsync(httpContext.Response, IdentityProblems.AccountMerged(), httpContext.RequestAborted).ConfigureAwait(false);
      }
    });

    webApplication.UseAuthentication();
    webApplication.UseAuthorization();
    webApplication.Use(async (httpContext, nextRequestDelegate) =>
    {
      if (httpContext.Request.Path.StartsWithSegments(MailExplorer.Route, StringComparison.OrdinalIgnoreCase) &&
          (!webApplication.Environment.IsDevelopment() || await MailCapture.OwnerAsync(httpContext).ConfigureAwait(false) is null))
      {
        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
      }

      await nextRequestDelegate(httpContext).ConfigureAwait(false);
    });
#if (tenancy)
    webApplication.UseTenantEndpoints();
#endif

    webApplication.UseAntiforgery();

    webApplication.UseFastEndpoints(config =>
    {
      config.Endpoints.RoutePrefix = null;
      config.Endpoints.AllowEmptyRequestDtos = true;
    });

    CommonServerModule.UseScalarApiReference(webApplication, ApiVersion, ApiTitle);
  }

  internal const string WebAuthnRoute = "/.well-known/webauthn";

  public static void ConfigureEndpoints(WebApplication webApplication)
  {
    webApplication.MapGet(WebAuthnRoute, (IRequestHostAccessor requestHostAccessor, IOptions<WebAuthnOptions> webAuthnOptions) =>
    {
      string? requestHost = requestHostAccessor.GetRequestHost();
      PasskeySite? passkeySite = webAuthnOptions.Value.Sites.SingleOrDefault(candidatePasskeySite =>
        candidatePasskeySite.RpId.Equals(requestHost, StringComparison.OrdinalIgnoreCase));
      return passkeySite is null ? Results.NotFound() : Results.Json(new { origins = passkeySite.ExactOrigins() });
    }).AllowAnonymous();
    MailEndpoints.Map(webApplication);
    if (webApplication.Environment.IsDevelopment())
    {
      webApplication.MapPost(MailExplorer.SessionPath, MailCapture.ExecuteAsync)
        .RequireAuthorization(PermissionIds.AdminAccess).ExcludeFromDescription();
    }

    BrandEndpoints.Map(webApplication);

    webApplication.MapStaticAssets();
    WebMcpDiscoveryEndpoint.Map(webApplication);
    AgentDiscoveryEndpoints.Map(webApplication);
    McpEndpoint.Map(webApplication, ApiVersion);
    WebBotAuthDirectory.Map(webApplication);
    TimeWarp.Architecture.Features.AgenticCheckout.AgenticCheckoutModule.Map(webApplication);
    webApplication.MapRazorComponents<App>()
      .AddInteractiveServerRenderMode()
      .AddInteractiveWebAssemblyRenderMode()
      .AddAdditionalAssemblies
      (
        typeof(TimeWarp.State.Blazor.AssemblyMarker).Assembly,
        typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly,
        typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly
      );

    webApplication.MapHealthChecks(TimeWarp.Foundation.Configuration.IngressPaths.WebServerHealthPath).AllowAnonymous();

    CommonServerModule.ConfigureEndpoints(webApplication);
    webApplication.MapHub<ChatHub>(ChatHubConstants.Route);
    webApplication.MapTimeWarpStateDevToolsClientConfig();
  }

  internal static void ConfigurePersistence(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    InMemoryAgentHumanLinkStoresModule.ConfigureServices(serviceCollection, configuration);
#if postgres
    PostgresDbModule.ConfigureServices(serviceCollection, configuration);
#endif
    serviceCollection.AddSingleton<AdvisoryLockRegistry>();
    serviceCollection.TryAddScoped<IAdvisoryLock, InMemoryAdvisoryLock>();
  }

  private static void ConfigureInfrastructure(IServiceCollection serviceCollection)
  {
    serviceCollection.AddHealthChecks();
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "EntraProvisioning settings and the entra.state journal are ignored. You can delete the file and remove the settings.")]
  private static partial void LogObsoleteProvisioning(ILogger logger);

  [LoggerMessage(Level = LogLevel.Information, Message = "Starting web host")]
  private static partial void LogStartingWebHost(ILogger logger);

  [LoggerMessage(Level = LogLevel.Information, Message = "EnvironmentName: {EnvironmentName}")]
  private static partial void LogEnvironmentName(ILogger logger, string environmentName);

  [LoggerMessage(Level = LogLevel.Critical, Message = "Host terminated unexpectedly")]
  private static partial void LogHostTerminatedUnexpectedly(ILogger logger, Exception exception);
}

