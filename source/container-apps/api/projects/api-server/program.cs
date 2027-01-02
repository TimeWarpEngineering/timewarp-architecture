#region Purpose
// Api.Server composition root: Aspire-enrolled host wiring Mediator and FastEndpoints.
#endregion

#region Design
// Cross-server setup is delegated to CommonServerModule; only Api-specific wiring belongs here.
// Configure* are public statics (IAspNetProgram) so integration-test hosts compose the exact
// same pipeline as production.
// Validators register from both the server and contracts assemblies — contracts own request
// validators, and only public validators are picked up (internals are deliberately excluded).
// Mediator pipeline behaviors run in registration order: Generic wraps FluentValidation.
// The host runs with RunAsync and returns 0 after a clean shutdown. Reachability is
// ServiceDefaults' live health check.
// Permissive CORS and Scalar (OpenAPI document UI) are development-only surfaces.
// OpenAPI document registration lives in CommonServerModule.AddOpenApi (FastEndpoints.OpenApi).
// Agent bearer scopes on that document come from AgentBearerPolicies, which names the same
// AgentTokenDefaults policies and AgentScopes values the AddPolicy calls require. TWA0024
// reads those AddPolicy names only when they are compile-time constants, so the calls stay here.
// Scalar maps after UseFastEndpoints so endpoint metadata is available.
// AllowEmptyRequestDtos=true so FE.OpenApi accepts propertyless request DTOs (EmptyRequestBinder
// already handles runtime binding; without the flag document generation throws).
// The Program class stays public because timewarp-testing names Api.Server.Program
// (WebApplicationHost<TProgram>). CA1515 is opted out on this file for that caller.
// Agent bearer: named agent-token scheme + scope policies (parity with web-server),
// AgentBearerStoresModule for IAgentTokenStore/IPrincipalStore, pipeline
// UseAuthentication → UseAuthorization → UseFastEndpoints. Ceremonies stay on web-server;
// see Design region on agent-bearer-stores-module-infrastructure.cs.
// ConfigureServices: AddValidatorsFromAssemblyContaining will register all public Validators as
// scoped but will NOT register internals. This feature is utilized.
// ConfigureServices: This will run all AbstractValidators in the FastEndpoints pipeline.
// ConfigureServices: Endpoints come only from these assemblies. Auto-discovery would also scan
// every loaded assembly, so an in-process test host picks up test stub endpoints → duplicate
// routes.
// ConfigureServices: Contact and license from repository metadata; root tags are declared without
// descriptions.
// ConfigureMiddleware: Auth before FastEndpoints so [EndpointAuthorize] policies see an
// authenticated principal (same order as web-server: UseAuthentication → UseAuthorization →
// UseFastEndpoints).
// ConfigureMiddleware: Empty request DTOs (propertyless Query/Command + EmptyRequestBinder) are
// first-class; FE.OpenApi otherwise throws when generating /openapi/*.json for those endpoints.
// ConfigureSettings: Placeholder signature: settings wiring lands here when api-server gains
// options binding.
#endregion

namespace TimeWarp.Architecture.Api.Server;

public class Program : IAspNetProgram
{
  const string ApiTitle = "TimeWarp.Architecture Api.Server API";
  const string ApiVersion = "v1";

  public static async Task<int> Main(string[] argumentArray)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(argumentArray);
    webApplicationBuilder.AddServiceDefaults();

    ConfigureConfiguration(webApplicationBuilder.Configuration);
    ConfigureServices(webApplicationBuilder.Services, webApplicationBuilder.Configuration);

    WebApplication webApplication = webApplicationBuilder.Build();

    webApplication.MapDefaultEndpoints();

    ConfigureMiddleware(webApplication);
    ConfigureEndpoints(webApplication);

    await webApplication.RunAsync().ConfigureAwait(false);
    return 0;
  }

  public static void ConfigureConfiguration(ConfigurationManager configurationManager)
  {
    CommonServerModule.ConfigureConfiguration(configurationManager);
  }

  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    CommonServerModule.ConfigureServices(serviceCollection, configuration);
    ConfigureSettings(serviceCollection, configuration);

    CorsPolicy.AnyCorsPolicy.Apply(serviceCollection);

    AgentBearerStoresModule.ConfigureServices(serviceCollection, configuration);
    MeteringModule.ConfigureServices(serviceCollection, configuration);
    serviceCollection.AddHttpContextAccessor();
    serviceCollection.AddScoped<IAgentCallerContext, AgentCallerContext>();

#if (tenancy)
    serviceCollection.AddTenancy();
#endif
    serviceCollection.AddAuthentication()
      .AddScheme<AuthenticationSchemeOptions, AgentTokenAuthenticationHandler>(AgentTokenDefaults.Scheme, _ => { });

    serviceCollection.AddAuthorizationBuilder()
      .AddPolicy
      (
        AgentTokenDefaults.IdentityReadPolicy,
        authorizationPolicyBuilder => authorizationPolicyBuilder
          .AddAuthenticationSchemes(AgentTokenDefaults.Scheme)
          .RequireAuthenticatedUser()
          .RequireClaim(AgentTokenDefaults.ScopeClaimType, AgentScopes.IdentityRead)
      )
      .AddPolicy
      (
        AgentTokenDefaults.DemoInvokePolicy,
        authorizationPolicyBuilder => authorizationPolicyBuilder
          .AddAuthenticationSchemes(AgentTokenDefaults.Scheme)
          .RequireAuthenticatedUser()
          .RequireClaim(AgentTokenDefaults.ScopeClaimType, AgentScopes.DemoInvoke)
      );

    serviceCollection.AddValidatorsFromAssemblyContaining<TimeWarp.Architecture.Api.Server.IAssemblyMarker>();
    serviceCollection.AddValidatorsFromAssemblyContaining<TimeWarp.Architecture.Api.Contracts.IAssemblyMarker>();

    serviceCollection.AddFastEndpoints(endpointDiscoveryOptions =>
    {
      endpointDiscoveryOptions.IncludeAbstractValidators = false;
      endpointDiscoveryOptions.DisableAutoDiscovery = true;
      endpointDiscoveryOptions.Assemblies = new[]
      {
        typeof(TimeWarp.Architecture.Api.Server.IAssemblyMarker).Assembly,
        typeof(TimeWarp.Architecture.Api.Contracts.IAssemblyMarker).Assembly
      };
    });

    CommonServerModule.AddOpenApi
    (
      serviceCollection,
      ApiVersion,
      ApiTitle,
      AgentBearerPolicies.OpenApiBearer(),
      openApiDocumentInfo: OpenApiDocumentInfo.FromAssembly(typeof(Program).Assembly, tagDescriptions: null)
    );
    serviceCollection.AddGeneratedMediator();
  }

  public static void ConfigureMiddleware(WebApplication webApplication)
  {
    CommonServerModule.ConfigureMiddleware(webApplication);

    webApplication.UseAuthentication();
    webApplication.UseAuthorization();
#if (tenancy)
    webApplication.UseTenantEndpoints();
#endif

    webApplication.UseFastEndpoints(config =>
    {
      config.Endpoints.RoutePrefix = null;
      config.Endpoints.AllowEmptyRequestDtos = true;
    });

    if (webApplication.Environment.IsDevelopment())
    {
      webApplication.UseCors(CorsPolicy.AnyCorsPolicy.Name);
      CommonServerModule.UseScalarApiReference(webApplication, ApiVersion, ApiTitle);
    }
  }

  public static void ConfigureEndpoints(WebApplication webApplication)
  {
    CommonServerModule.ConfigureEndpoints(webApplication);
  }

  private static void ConfigureSettings(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    _ = serviceCollection;
    _ = configuration;
  }
}
