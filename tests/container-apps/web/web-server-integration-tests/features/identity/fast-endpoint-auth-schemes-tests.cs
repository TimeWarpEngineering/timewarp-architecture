#region Purpose
// Falsifiable FastEndpoints + ASP.NET Core proof of when a non-default authentication scheme runs.
#endregion

#region Design
// Isolates FastEndpoints Policies() vs AuthSchemes() against ASP.NET Core
// PolicyEvaluator.AuthenticateAsync. A full web-server HostGraph cannot strip AuthenticationSchemes
// off product contracts, so this boots a TestServer with four probe endpoints and two schemes:
// default "cookies" (unused by the probe-header requests) and named "probe" (succeeds on X-Probe).
// Proven:
// A. Policies-only + named policy AddAuthenticationSchemes("probe") — probe handler runs
// (Combine copies policy schemes; api-server GetAgentBearerIdentity lives this way).
// B. Policies-only + named policy with no schemes — probe does not run, 401 (post-182
// PermissionIds registration; PolicyEvaluator no-ops; only UseAuthentication's default
// scheme ran).
// C. AuthSchemes("probe") + Policies(...) against a no-scheme policy — probe runs (current
// web [EndpointAuthorize(AuthenticationSchemes)] emission).
// ProbeAuthenticationHandler increments a counter at the top of HandleAuthenticateAsync (same
// rigor as throw-in-handler instrumentation, durable). Authenticated probes return
// 204 NoContent (FE empty-response default) — tests assert IsSuccessStatusCode, not 200.
#endregion

namespace FastEndpointAuthSchemes_;

internal class ProbeScheme_Given_
{
  private const string ProbeHeader = "X-Probe";
  private const string ProbeScheme = "probe";
  private const string CookieScheme = "cookies";
  private const string PolicyWithSchemes = "with-schemes";
  private const string PolicyNoSchemes = "no-schemes";

  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ProbeScheme_Given_>();

  public static async Task SetupOnce()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(
      new WebApplicationOptions { EnvironmentName = Environments.Development });
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.Logging.ClearProviders();

    webApplicationBuilder.Services
      .AddAuthentication(CookieScheme)
      .AddScheme<AuthenticationSchemeOptions, CookieAuthenticationHandler>(CookieScheme, _ => { })
      .AddScheme<AuthenticationSchemeOptions, ProbeAuthenticationHandler>(ProbeScheme, _ => { });

    webApplicationBuilder.Services.AddAuthorizationBuilder()
      .AddPolicy(
        PolicyWithSchemes,
        authorizationPolicyBuilder => authorizationPolicyBuilder.AddAuthenticationSchemes(ProbeScheme).RequireAuthenticatedUser())
      .AddPolicy(
        PolicyNoSchemes,
        authorizationPolicyBuilder => authorizationPolicyBuilder.RequireAuthenticatedUser());

    webApplicationBuilder.Services.AddFastEndpoints(endpointDiscoveryOptions =>
    {
      endpointDiscoveryOptions.DisableAutoDiscovery = true;
      endpointDiscoveryOptions.Assemblies = [typeof(PoliciesOnlyWithPolicySchemesEndpoint).Assembly];
      endpointDiscoveryOptions.Filter = type => type.Namespace == typeof(PoliciesOnlyWithPolicySchemesEndpoint).Namespace
        && type.Name.EndsWith("Endpoint", StringComparison.Ordinal);
    });

    WebApplication = webApplicationBuilder.Build();
    WebApplication.UseAuthentication();
    WebApplication.UseAuthorization();
    WebApplication.UseFastEndpoints(config => config.Endpoints.RoutePrefix = null);
    await WebApplication.StartAsync();
    HttpClient = WebApplication.GetTestClient();
  }

  public static async Task CleanUpOnce()
  {
    HttpClient?.Dispose();
    HttpClient = null;
    if (WebApplication is not null)
    {
      await WebApplication.DisposeAsync();
      WebApplication = null;
    }
  }

  public static Task Setup()
  {
    ProbeAuthenticationHandler.Reset();
    return Task.CompletedTask;
  }

  public static async Task PoliciesOnly_And_PolicyListsProbe_Should_Invoke_Probe()
  {
    HttpResponseMessage httpResponseMessage = await SendProbeAsync("/probe/policies-only-with-policy-schemes");

    ProbeAuthenticationHandler.InvokeCount.ShouldBeGreaterThan(
      0,
      "Named-policy AddAuthenticationSchemes must reach PolicyEvaluator via Combine when FastEndpoints emits Policies(...) only.");
    httpResponseMessage.IsSuccessStatusCode.ShouldBeTrue(
      $"Authenticated probe must not 401/403 (got {(int)httpResponseMessage.StatusCode} {httpResponseMessage.StatusCode}).");
  }

  public static async Task PoliciesOnly_And_PolicyHasNoSchemes_Should_Not_Invoke_Probe()
  {
    HttpResponseMessage httpResponseMessage = await SendProbeAsync("/probe/policies-only-no-policy-schemes");

    ProbeAuthenticationHandler.InvokeCount.ShouldBe(
      0,
      "A Policies-only endpoint against a policy with no AddAuthenticationSchemes must not authenticate a non-default scheme (post-182 PermissionIds shape).");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task AuthSchemesPlusPolicies_And_PolicyHasNoSchemes_Should_Invoke_Probe()
  {
    HttpResponseMessage httpResponseMessage = await SendProbeAsync("/probe/authschemes-no-policy-schemes");

    ProbeAuthenticationHandler.InvokeCount.ShouldBeGreaterThan(
      0,
      "FastEndpoints AuthSchemes(...) must invoke the named scheme even when the named policy lists none.");
    httpResponseMessage.IsSuccessStatusCode.ShouldBeTrue(
      $"Authenticated probe must not 401/403 (got {(int)httpResponseMessage.StatusCode} {httpResponseMessage.StatusCode}).");
  }

  public static async Task AuthSchemesPlusPolicies_And_PolicyListsProbe_Should_Invoke_Probe()
  {
    HttpResponseMessage httpResponseMessage = await SendProbeAsync("/probe/authschemes-with-policy-schemes");

    ProbeAuthenticationHandler.InvokeCount.ShouldBeGreaterThan(0);
    httpResponseMessage.IsSuccessStatusCode.ShouldBeTrue(
      $"Authenticated probe must not 401/403 (got {(int)httpResponseMessage.StatusCode} {httpResponseMessage.StatusCode}).");
  }

  private static async Task<HttpResponseMessage> SendProbeAsync(string path)
  {
    HttpClient.ShouldNotBeNull();
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, path);
    httpRequestMessage.Headers.Add(ProbeHeader, "1");
    return await HttpClient.SendAsync(httpRequestMessage);
  }
}

internal sealed class CookieAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
  public CookieAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> optionsMonitor,
    ILoggerFactory loggerFactory,
    UrlEncoder urlEncoder)
    : base(optionsMonitor, loggerFactory, urlEncoder)
  {
  }

  protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    => Task.FromResult(AuthenticateResult.NoResult());
}

internal sealed class ProbeAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
  private static int InvokeCounter;

  public static int InvokeCount => Volatile.Read(ref InvokeCounter);

  public static void Reset() => Volatile.Write(ref InvokeCounter, 0);

  public ProbeAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> optionsMonitor,
    ILoggerFactory loggerFactory,
    UrlEncoder urlEncoder)
    : base(optionsMonitor, loggerFactory, urlEncoder)
  {
  }

  protected override Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    Interlocked.Increment(ref InvokeCounter);
    if (!Request.Headers.ContainsKey("X-Probe"))
    {
      return Task.FromResult(AuthenticateResult.NoResult());
    }

    ClaimsIdentity claimsIdentity = new(Scheme.Name);
    claimsIdentity.AddClaim(new Claim(ClaimTypes.NameIdentifier, "probe-user"));
    ClaimsPrincipal claimsPrincipal = new(claimsIdentity);
    AuthenticationTicket authenticationTicket = new(claimsPrincipal, Scheme.Name);
    return Task.FromResult(AuthenticateResult.Success(authenticationTicket));
  }
}

internal sealed class PoliciesOnlyWithPolicySchemesEndpoint : EndpointWithoutRequest
{
  public override void Configure()
  {
    Get("/probe/policies-only-with-policy-schemes");
    Policies("with-schemes");
  }

  public override Task HandleAsync(CancellationToken ct)
  {
    _ = ct;
    return Task.CompletedTask;
  }
}

internal sealed class PoliciesOnlyNoPolicySchemesEndpoint : EndpointWithoutRequest
{
  public override void Configure()
  {
    Get("/probe/policies-only-no-policy-schemes");
    Policies("no-schemes");
  }

  public override Task HandleAsync(CancellationToken ct)
  {
    _ = ct;
    return Task.CompletedTask;
  }
}

internal sealed class AuthSchemesNoPolicySchemesEndpoint : EndpointWithoutRequest
{
  public override void Configure()
  {
    Get("/probe/authschemes-no-policy-schemes");
    AuthSchemes("probe");
    Policies("no-schemes");
  }

  public override Task HandleAsync(CancellationToken ct)
  {
    _ = ct;
    return Task.CompletedTask;
  }
}

internal sealed class AuthSchemesWithPolicySchemesEndpoint : EndpointWithoutRequest
{
  public override void Configure()
  {
    Get("/probe/authschemes-with-policy-schemes");
    AuthSchemes("probe");
    Policies("with-schemes");
  }

  public override Task HandleAsync(CancellationToken ct)
  {
    _ = ct;
    return Task.CompletedTask;
  }
}
