#region Purpose
// Blazor WebAssembly entry point: composes auth, TimeWarp.State, and API services for the SPA.
#endregion

#region Design
// ConfigureServices is public static so integration tests and Web.Server prerender compose the
// same container as the app. Auth is runtime-config-gated (tasks 145-009 + RFC 219 D10):
//   1. Development/Testing + Authentication:UseMock → MockAuthenticationRegistration
//   2. else IdentitySessionAuthenticationRegistration (passkey cookie via GetCurrentSession)
// Named Entra is a BFF challenge, not a WASM MSAL session. Fail-closed: Production never activates
// mock even when UseMock is true. optional MOCK_WEB_API still compile-time for
// offline SPA API fakes. Template symbols (api, grpc) trim optional services. API services use
// explicit factories so DI does not guess constructors. Default culture is forced to ISO date
// patterns for deterministic rendering. SetIsoCulture hardcodes en-US: Profile.Language is a
// stored preference only (task 205-002). Missing UI resources fall back to English until a
// later i18n task ships translations and wires DefaultThreadCurrentUICulture.
//
// Task 145-009 R2-1 fix: ConfigureServices takes environmentName as a REQUIRED explicit
// parameter — there is deliberately no config-derived overload. An earlier 2-arg overload used to
// fall back to configuration["ASPNETCORE_ENVIRONMENT"] ?? ["DOTNET_ENVIRONMENT"], which reads
// IConfiguration content, NOT the real IHostEnvironment: on a genuinely Production-booted host
// (real env var unset), any later-loaded config provider (appsettings, CLI args, …) setting either
// key activated mock auth — proven dynamically in round-2 review. Every caller now passes the real
// environment: this file's own Main passes builder.HostEnvironment.Environment (WASM host); Web.Server
// resolves the true IHostEnvironment (never IConfiguration) and passes it in explicitly — see
// Web.Server.Program's ConfigureServices Design region.
// Task 205-003: WASM named HttpClients attach BrowserRequestCredentialsHandler (fetch
// credentials SameOrigin) so the identity-session cookie rides on PUT/GET to the SPA origin.
// Task 312: every WASM named client targets the origin the SPA was served from (the ingress on
// every target). The gRPC client adds IngressPaths.GrpcPathPrefix; the browser never receives
// internal service URIs (the /service-discovery endpoint and ServiceUriProvider are gone).
//
// No new template.json feature flag for identity/x402 (they ship with the template); Entra is a
// runtime config switch, not a compile-time DefineConstants symbol (avoids TWA0008/0010 dual paths).
//
// TimeWarp.State 12.0.0-beta.15 registers Blazor services with AddTimeWarpStateBlazor.
// Call it after AddTimeWarpState so RenderSubscriptionsPostProcessor can be constructed.
// Task 278: JavaScript dispatch is opt-in since TimeWarp.State 12.0.0-beta.8. AllowJavaScriptDispatch
// is the allow-list (today only the Counter demo's IncrementCounter, under the
// IncrementCounterActionSet.JavaScriptAlias wire name so counter.ts never spells the CLR type name);
// it is public so SPA test hosts register the same list instead of copying it.
// Task 513: Main reads GET /brand.json (BrandDocument) into its configuration before
// ConfigureServices, so BrandOptions has one source: web-server configuration. The SPA's
// wwwroot appsettings.json carries no BrandOptions section.
// Task 335-002: AddStateDevToolsExportAsync (Main only, never ConfigureServices: web-server prerender
// has its own server exporter) posts browser store spans to the State DevTools inspector. In
// Development it asks web-server for the inspector origin (GET /_timewarp/state-devtools, mapped by
// Web.Server.Program.ConfigureEndpoints) and registers the exporter only when an origin resolves;
// snapshots turn on only then. The package reference is Debug-only and the call compiles only with
// the DEBUG symbol, so a Release build or publish has neither the assembly nor the call. Each DEBUG
// block sits inside the cnd:noEmit escape so dotnet new keeps it: DEBUG is not a template symbol.
// Snapshots resolve type info from StateJsonContext (task 484, TWS0013) and fall back to reflection
// for a state it does not list (TimeWarp.State.Plus): Debug WebAssembly is not trimmed, and a failed
// snapshot never fails the action. A Development Debug start without an inspector costs one discovery GET 204.
// Task 536-003: AskDiagnostics is registered for every host and posts browser breadcrumbs
// only when environmentName is Development (ordinal). Testing stays a no-op.
// AddStateDevToolsExportAsync: exports browser TimeWarp.State action spans to the State DevTools
// inspector. Development only, and only when web-server's discovery route returns an origin (the
// AppHost set TIMEWARP_STATE_DEVTOOLS_ENDPOINT to the DevTools host, timewarp-dev-tools, in run
// mode). Otherwise nothing is registered.
// SetIsoCulture: English UI fallback: do not read Profile.Language here. Stored locale recognition
// is independent of applied UI culture until i18n resources exist for that tag.
// ConfigureServices: Compose SPA services. environmentName drives the fail-closed mock-auth gate
// (Development/Testing + Authentication:UseMock) and MUST be the caller's real IHostEnvironment
// EnvironmentName (or WebAssembly HostEnvironment.Environment) — never a value read back out of
// configuration. Unknown/absent (null/empty) is fail-closed — mock auth is never activated.
// ConfigureServices: AddTimeWarpState no longer registers a mediator. State 12.0.0-beta.3 scopes
// store handlers to ClientPipeline; this host owns the generator call.
// ConfigureServices: Opt-in [CatalogAction] registry (TimeWarp.State 12.0.0-beta.7) for the Ctrl-K
// palette and agent tools. Only web-spa declares cataloged actions; Plus declares none, so it is
// not named.
// ConfigureServices: Visited addresses, newest first. Activated by Routes.razor's @inject so it
// sees the first navigation.
#endregion

namespace TimeWarp.Architecture.Web.Spa;

public static class Program
{
  public static async Task Main(string[] args)
  {
    var webAssemblyHostBuilder = WebAssemblyHostBuilder.CreateDefault(args);
    SetIsoCulture();
    webAssemblyHostBuilder.Logging.AddConfiguration(webAssemblyHostBuilder.Configuration.GetSection("Logging"));
    await BrandDocument.LoadAsync(webAssemblyHostBuilder.Configuration, new Uri(webAssemblyHostBuilder.HostEnvironment.BaseAddress), CancellationToken.None);

    ConfigureServices(webAssemblyHostBuilder.Services, webAssemblyHostBuilder.Configuration, webAssemblyHostBuilder.HostEnvironment.Environment);
//-:cnd:noEmit
#if DEBUG
    await AddStateDevToolsExportAsync(webAssemblyHostBuilder);
#endif
//+:cnd:noEmit
    Uri serviceOriginUri = new(new Uri(webAssemblyHostBuilder.HostEnvironment.BaseAddress), "/");
    webAssemblyHostBuilder.Services.AddTransient<BrowserRequestCredentialsHandler>();
    webAssemblyHostBuilder.Services.AddHttpClient(ServiceNames.WebServiceName, httpClient => httpClient.BaseAddress = serviceOriginUri)
      .AddHttpMessageHandler<BrowserRequestCredentialsHandler>();
#if api
    webAssemblyHostBuilder.Services.AddHttpClient(ServiceNames.ApiServiceName, httpClient => httpClient.BaseAddress = serviceOriginUri)
      .AddHttpMessageHandler<BrowserRequestCredentialsHandler>();
#endif
#if grpc
    webAssemblyHostBuilder.Services.AddHttpClient(ServiceNames.GrpcServiceName, httpClient => httpClient.BaseAddress = new Uri(serviceOriginUri, $"{IngressPaths.GrpcPathPrefix.TrimStart('/')}/"));
#endif

    await using WebAssemblyHost webAssemblyHost = webAssemblyHostBuilder.Build();
    await webAssemblyHost.RunAsync();
  }

//-:cnd:noEmit
#if DEBUG
  [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Debug-only DevTools snapshots; Debug WebAssembly is not trimmed.")]
  [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Debug-only DevTools snapshots; Debug WebAssembly is not AOT-compiled.")]
  private static async Task AddStateDevToolsExportAsync(WebAssemblyHostBuilder webAssemblyHostBuilder)
  {
    string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
    (
      webAssemblyHostBuilder.HostEnvironment.IsDevelopment(),
      webAssemblyHostBuilder.Configuration[TimeWarpStateDevToolsWasm.EndpointConfigurationKey],
      webAssemblyHostBuilder.HostEnvironment.BaseAddress
    );
    if (endpoint is null)
    {
      return;
    }

    webAssemblyHostBuilder.Services.AddTimeWarpStateTelemetry
    (
      timeWarpStateTelemetryOptions =>
      {
        timeWarpStateTelemetryOptions.IncludeSnapshots = true;
        timeWarpStateTelemetryOptions.JsonSerializerOptions =
          new JsonSerializerOptions(JsonSerializerDefaults.Web)
          {
            TypeInfoResolver = JsonTypeInfoResolver.Combine(StateJsonContext.Default, new DefaultJsonTypeInfoResolver()),
          };
      }
    );
    webAssemblyHostBuilder.Services.AddTimeWarpStateDevToolsWasmExporter(endpoint);
  }
#endif
//+:cnd:noEmit

  private static void SetIsoCulture()
  {
    var isoCultureInfo =
      new CultureInfo("en-US")
      {
        DateTimeFormat =
        {
          ShortDatePattern = "yyyy-MM-dd", LongDatePattern = "yyyy-MM-ddTHH:mm:ss"
        }
      };

    CultureInfo.DefaultThreadCurrentCulture = isoCultureInfo;
    CultureInfo.DefaultThreadCurrentUICulture = isoCultureInfo;
  }

  public static void AllowJavaScriptDispatch(JavaScriptDispatchBuilder javaScriptDispatchBuilder) =>
    javaScriptDispatchBuilder.Allow<CounterState.IncrementCounterActionSet.Action>(CounterState.IncrementCounterActionSet.JavaScriptAlias);

  public static void ConfigureServices
  (
    IServiceCollection serviceCollection,
    IConfiguration configuration,
    string? environmentName
  )
  {
    if (!MockAuthenticationRegistration.TryAddSpaMockAuthentication(serviceCollection, configuration, environmentName))
    {
      IdentitySessionAuthenticationRegistration.AddSpaIdentitySessionAuthentication(serviceCollection);
    }

    serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
    serviceCollection.AddScoped<IAuthorizationHandler, DirectoryAvailabilityHandler>();
    if (string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase))
    {
      serviceCollection.AddSingleton<IAuthorizationHandler, DevelopmentMailHandler>();
    }

    serviceCollection.AddFluentUIComponents();
    serviceCollection.AddScoped<IConfirmationService, DialogConfirmationService>();
    serviceCollection.AddSingleton(TimeProvider.System);
    serviceCollection.AddBlazoredSessionStorage();
    serviceCollection.AddBlazoredLocalStorage();

    ConfigureSettings(serviceCollection, configuration);
    serviceCollection.AddWebSpaGeneratedMediator();
    serviceCollection.AddTimeWarpState
    (
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.Assemblies =
          new[]
          {
            typeof(Web.Spa.IAssemblyMarker).GetTypeInfo().Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).GetTypeInfo().Assembly,
          };
        timeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver =
          JsonTypeInfoResolver.Combine(StateJsonContext.Default, new DefaultJsonTypeInfoResolver());
      }
    );
    serviceCollection.AddTimeWarpStateBlazor();

    serviceCollection.AddActionCatalog(typeof(Web.Spa.IAssemblyMarker).GetTypeInfo().Assembly);
    serviceCollection.AddScoped<PageAgentRoute>();
    bool developmentDiagnostics = string.Equals(environmentName, "Development", StringComparison.Ordinal);
    serviceCollection.AddScoped(serviceProvider =>
      new AskDiagnostics(developmentDiagnostics, serviceProvider.GetService<IJSRuntime>()));
    serviceCollection.AddScoped<AgentCallOutcome>();
    serviceCollection.AddScoped<WebMcpApprovalGate>();
    serviceCollection.AddScoped<WebMcpDispatcher>();
    serviceCollection.AddScoped<JsWebMcpModelContext>();
    serviceCollection.AddScoped<WebMcpPublisher>();
    serviceCollection.AddScoped<AskConversationThreads>();
    serviceCollection.AddScoped<AskAgentSession>();
    serviceCollection.AddScoped<IActionDisplayOverride, AskAssistantDisplayOverride>();
    serviceCollection.AddJavaScriptDispatch(AllowJavaScriptDispatch);

    serviceCollection.AddTimeWarpStatePersistence();

    serviceCollection.AddScoped<ChatHubConnection>();
    serviceCollection.AddScoped<PasskeyCeremonyClient>();
    serviceCollection.AddScoped<NotificationState.NavigationListener>();
    serviceCollection.AddScoped<UnsavedChangesState.NavigationListener>();
    serviceCollection.AddScoped<FormDraftSession>();
    serviceCollection.AddScoped<NavigationPromptGate>();
    serviceCollection.AddScoped<NavigationHistory>();

    serviceCollection.AddScoped<IWebServerApiService>
    (
      serviceProvider =>
      {
        IAccessTokenProvider accessTokenProvider = serviceProvider.GetRequiredService<IAccessTokenProvider>();
        IHttpClientFactory httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
        IOptions<JsonSerializerOptions> options = serviceProvider.GetRequiredService<IOptions<JsonSerializerOptions>>();
        var realWebServerApiService = new WebServerApiService(accessTokenProvider, httpClientFactory, options);
#if MOCK_WEB_API
        ILogger<MockWebApiService> logger = serviceProvider.GetRequiredService<ILogger<MockWebApiService>>();
        return new MockWebApiService(realWebServerApiService, logger, serviceProvider);
#else
        return realWebServerApiService;
#endif
      }
    );

    serviceCollection.AddScoped<IChatClient, RelayChatClient>();
#if api
    serviceCollection.AddScoped<IApiServerApiService>
    (
      serviceProvider =>
      {
        IHttpClientFactory httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
        IAccessTokenProvider accessTokenProvider = serviceProvider.GetRequiredService<IAccessTokenProvider>();
        IOptions<JsonSerializerOptions> options = serviceProvider.GetRequiredService<IOptions<JsonSerializerOptions>>();

        return new ApiServerApiService(httpClientFactory, accessTokenProvider, options);
      }
    );
#endif

    serviceCollection.Configure<JsonSerializerOptions>(ContractSerializationDefaults.Apply);

#if grpc
    SuperheroModule.ConfigureServices(serviceCollection, configuration);
#endif
    serviceCollection.AddSingleton(serviceCollection);
  }

  private static void ConfigureSettings(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection
      .AddFluentValidatedOptions<BlazorSettings, BlazorSettingsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<BrandOptions, BrandOptionsValidator>(configuration)
      .ValidateOnStart();

  }
}
