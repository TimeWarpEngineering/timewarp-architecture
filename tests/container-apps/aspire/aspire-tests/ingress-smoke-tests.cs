#region Purpose
// Request-level smoke THROUGH the YARP ingress: guards the http-endpoint forwarding to
// Web.Server that the 2026-07-22 RemoteCertificateNameMismatch 502 shipped around — backend health
// checks alone proved 'backends up', not 'requests flow'. The ingress
// SETS X-Forwarded-Host after trusted-proxy forwarding. Loopback is trusted, so the test client's
// X-Forwarded-Host is honored. The untrusted-peer case is the standalone yarp suite.
// Extended: proves the GENERATED Web.Server /api carve-outs
// (WebServerApiRoutePrefixes) actually reach Web.Server through the ingress — including
// /api/identity (the drift that shipped unreachable) and /api/admin/roles (a live drift the
// hand-maintained list had dropped). Also proves a first run against an empty
// database logs no Error from web-server.
// Framework: Jaribu MTP — SetupOnce replaces xUnit IClassFixture/IAsyncLifetime.
#endregion

#region Design
// Closed-box Aspire.Hosting.Testing lane: full AppHost graph, zero
// DI mocks. SetupOnce starts DistributedApplication once per class; CleanUpOnce disposes.
// Health-gate web→api→ingress, then wait for web-migrations to reach a terminal state (the
// AppHost carries no wait edge there, and this suite's ephemeral Postgres means migrations
// always have real work to do), then poll ingress reachability (DCP proxy race).
// SetupOnce: without that wait, DB-backed requests race the migration on every run.
// Because Postgres is ephemeral, every run is a first run against an empty database.
// SetupOnce watches web-server's console from creation (the logger service is keyed by the DCP
// instance id, known only from the first resource notification; the backlog replays to a late
// watcher) so a fact can assert that first boot logged no Error.
// Suite-shaped under tests/ per hybrid topology policy — not co-located under features/.
// Web-only: every fact targets Web.Server and WebServerApiRoutePrefixes is generated only with
// web on, so .template.config excludes this whole file under --web false.
// The ingress gates and every through-ingress fact compile only with the yarp flag.
// With --yarp false the AppHost has no ingress resource; the class still boots the graph and runs
// the facts that target web-server and the state dev tools directly (first-run log check, dev
// tools UI). Likewise the api-server gate and the api-route fact compile only with the api flag, and the
// web-migrations gate only with the postgres flag.
// FirstRunOnEmptyDatabase_Should_LogNoErrorFromWebServer: A faulted or ended watch would otherwise surface only as a bare timeout.
// TrustedForwardedHostThroughIngress_Should_SelectThatHost: The client reaches the ingress from loopback, which is a trusted proxy. Its X-Forwarded-Host is applied before Set. not-allowed.example is not an approved RP ID.
// TrustedForwardedHostNamingAllowedRpIdThroughIngress_Should_SelectThatRpId: A foreign Host plus a trusted X-Forwarded-Host of an allowed RP ID selects that RP ID. An untrusted peer is covered by the standalone yarp suite: this closed-box client cannot present a non-loopback remote address.
// RolesThroughIngress_Should_Forbidden_Given_MockPrincipal_WithoutAdminRole: a closed-box mock principal authenticates (identity-session-compatible scheme) but effective roles default to Member only. PermissionIds admin policies require Administrator, so the response is 403, not 401 or 404. That proves the ingress routes to Web.Server and the role policy runs. In-proc roles-authorization-tests cover the Administrator 200 path via IPrincipalRoleStore.
// WebServerApiRoutePrefixes_Should_CoverIdentityAndHello: compile-time proof, no running app: the generator produced the Web.Server /api carve-outs the ingress loops over. api/identity is the shape that fell through to the Api.Server catch-all; api/hello is the anonymous demo route. Both must be present for the HTTP facts above to be meaningful. api/analytics is TrackEvent and lives under api/, so the ingress must carve it out.
// DevToolsHost_Should_ListAndRenderPlugins: the app's DevTools host (task 595, resource
// timewarp-dev-tools) starts, its /_devtools/plugins list names every bundled plugin, and
// each route renders its plugin marker. The Diagrams checks verify that the catalog lists
// real class models without error badges and the first selection renders a class SVG.
// Aspire has two minutes to build and start the host.
// The HTTP checks get a separate five minutes because the first GETs for Repo Explorer
// and Diagrams each wait for the full solution to load during prerender.
// WebServerAliveThroughIngress_Should_ReturnHealthy: a healthy status-text body proves the route reached web-server's /alive. The SPA catch-all would return the shell HTML.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal partial class IngressSmoke_Given_
{
  private static DistributedApplication? DistributedApplication;
  private static readonly ConcurrentQueue<string> WebServerLogLinesConcurrentQueue = new();
  private static CancellationTokenSource? WebServerLogWatchCancellationTokenSource;
  private static Task? WebServerLogWatchTask;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<IngressSmoke_Given_>();

  public static async Task SetupOnce()
  {
    IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await ClosedBoxAppHost.CreateAsync("--Authentication:UseMock=true");

    DistributedApplication = await appHostDistributedApplicationTestingBuilder.BuildAsync();

    WebServerLogWatchCancellationTokenSource = new CancellationTokenSource();
    WebServerLogWatchTask = WatchWebServerLogsAsync(DistributedApplication, WebServerLogWatchCancellationTokenSource.Token);

    await DistributedApplication.StartAsync();

    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromMinutes(4));
    await DistributedApplication.ResourceNotifications.WaitForResourceHealthyAsync("web-server", cancellationTokenSource.Token);
#if api
    await DistributedApplication.ResourceNotifications.WaitForResourceHealthyAsync("api-server", cancellationTokenSource.Token);
#endif
#if yarp
    await DistributedApplication.ResourceNotifications.WaitForResourceHealthyAsync("ingress", cancellationTokenSource.Token);
#endif
#if postgres

    string migrationState = await DistributedApplication.ResourceNotifications.WaitForResourceAsync
    (
      "web-migrations",
      KnownResourceStates.TerminalStates,
      cancellationTokenSource.Token
    );
    migrationState.ShouldBe
    (
      KnownResourceStates.Finished,
      $"web-migrations ended in '{migrationState}', not Finished — schema is not applied."
    );
#endif
#if yarp

    await WaitForIngressReachableAsync(cancellationTokenSource.Token);
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (WebServerLogWatchCancellationTokenSource is not null)
    {
      await WebServerLogWatchCancellationTokenSource.CancelAsync();
      try
      {
        await WebServerLogWatchTask!;
      }
      catch (OperationCanceledException)
      {
      }

      WebServerLogWatchCancellationTokenSource.Dispose();
      WebServerLogWatchCancellationTokenSource = null;
    }

    if (DistributedApplication is not null)
    {
      await DistributedApplication.DisposeAsync();
      DistributedApplication = null;
    }
  }

  [GeneratedRegex(@"\x1B\[[0-9;]*m")]
  private static partial Regex AnsiEscape();

  private static async Task WatchWebServerLogsAsync(DistributedApplication distributedApplication, CancellationToken cancellationToken)
  {
    string? webServerResourceId = null;
    await foreach (ResourceEvent resourceEvent in distributedApplication.ResourceNotifications.WatchAsync(cancellationToken))
    {
      if (resourceEvent.Resource.Name == "web-server" && resourceEvent.ResourceId != resourceEvent.Resource.Name)
      {
        webServerResourceId = resourceEvent.ResourceId;
        break;
      }
    }

    ResourceLoggerService resourceLoggerService = distributedApplication.Services.GetRequiredService<ResourceLoggerService>();
    await foreach (IReadOnlyList<LogLine> batch in resourceLoggerService.WatchAsync(webServerResourceId!).WithCancellation(cancellationToken))
    {
      foreach (LogLine logLine in batch)
      {
        WebServerLogLinesConcurrentQueue.Enqueue(AnsiEscape().Replace(logLine.Content, string.Empty));
      }
    }
  }
#if yarp

  private static async Task WaitForIngressReachableAsync(CancellationToken cancellationToken)
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");
    HttpRequestException? lastHttpRequestException = null;
    int attempts = 0;

    while (true)
    {
      if (cancellationToken.IsCancellationRequested)
      {
        throw new TimeoutException(
          $"Ingress never returned an HTTP response after {attempts} attempts.", lastHttpRequestException);
      }

      try
      {
        using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/", cancellationToken);
        return;
      }
      catch (HttpRequestException httpRequestException)
      {
        lastHttpRequestException = httpRequestException;
        attempts++;
        await Task.Delay(TimeSpan.FromMilliseconds(500), CancellationToken.None);
      }
    }
  }
#endif

  public static async Task FirstRunOnEmptyDatabase_Should_LogNoErrorFromWebServer()
  {
    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromMinutes(3));
    while (!WebServerLogLinesConcurrentQueue.Any(line => line.Contains("Application started", StringComparison.Ordinal)))
    {
      if (WebServerLogWatchTask!.IsCompleted)
      {
        await WebServerLogWatchTask;
        throw new InvalidOperationException(
          $"web-server log watch ended after {WebServerLogLinesConcurrentQueue.Count} lines without 'Application started'.");
      }

      if (cancellationTokenSource.IsCancellationRequested)
      {
        throw new TimeoutException(
          $"web-server log watch saw {WebServerLogLinesConcurrentQueue.Count} lines but no 'Application started':{Environment.NewLine}"
          + string.Join(Environment.NewLine, WebServerLogLinesConcurrentQueue.Take(40)));
      }

      await Task.Delay(TimeSpan.FromMilliseconds(200), CancellationToken.None);
    }

    string[] errorLines =
    [
      .. WebServerLogLinesConcurrentQueue.Where(line =>
        line.Contains("fail:", StringComparison.Ordinal)
        || line.Contains("crit:", StringComparison.Ordinal)
        || line.Contains("42P01", StringComparison.Ordinal))
    ];
    errorLines.ShouldBeEmpty(string.Join(Environment.NewLine, errorLines));
  }

  public static async Task DevToolsHost_Should_ListAndRenderPlugins()
  {
    using CancellationTokenSource startupCancellationTokenSource = new(TimeSpan.FromMinutes(2));
    await DistributedApplication!.ResourceNotifications.WaitForResourceAsync("timewarp-dev-tools", KnownResourceStates.Running, startupCancellationTokenSource.Token);

    TimeSpan requestTimeout = TimeSpan.FromMinutes(5);
    using CancellationTokenSource cancellationTokenSource = new(requestTimeout);
    using HttpClient httpClient = DistributedApplication.CreateHttpClient("timewarp-dev-tools", "http");
    httpClient.Timeout = requestTimeout;

    using HttpResponseMessage pluginsHttpResponseMessage = await httpClient.GetAsync("/_devtools/plugins", cancellationTokenSource.Token);
    pluginsHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string plugins = await pluginsHttpResponseMessage.Content.ReadAsStringAsync(cancellationTokenSource.Token);
    using JsonDocument catalogJsonDocument = JsonDocument.Parse(plugins);
    string[] pluginIds = catalogJsonDocument.RootElement.GetProperty("plugins").EnumerateArray()
      .Select(plugin => plugin.GetProperty("id").GetString() ?? string.Empty).ToArray();
    pluginIds.ShouldBe(["state", "repo-explorer", "diagrams", "about"]);

    foreach (string pluginId in pluginIds)
    {
      string marker = pluginId switch
      {
        "state" => "state-inspector",
        "about" => "about-plugins",
        _ => pluginId
      };
      string body = await httpClient.GetStringAsync($"/{pluginId}", cancellationTokenSource.Token);
      body.ShouldContain($"data-qa=\"{marker}\"");
      if (pluginId == "diagrams")
      {
        body.ShouldContain("data-name=\"Observed packages\"");
        body.ShouldContain("data-kind=\"class-model\" data-name=\"agent-human-links\"");
        body.ShouldContain("data-kind=\"class-model\" data-name=\"roles\"");
        body.ShouldContain("data-kind=\"class-model\" data-name=\"profiles\"");
        body.ShouldNotContain("data-qa=\"diagrams-item-error\"");
        body.ShouldContain("data-qa=\"viewport-stage\"");
        body.ShouldContain("<svg xmlns=\"http://www.w3.org/2000/svg\" class=\"pele pele-class\"");
      }
    }
  }
#if yarp

  public static async Task RootThroughIngress_Should_ReturnSpaShell()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain("_framework/blazor.web.js");
  }

  public static async Task WebServerAliveThroughIngress_Should_ReturnHealthy()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarp.Foundation.Configuration.IngressPaths.WebServerAlivePath);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldBe("Healthy");
  }

  public static async Task WebRouteThroughIngressWithForeignHost_Should_ReturnOk()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");

    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/api/hello?Name=Smoke");
    httpRequestMessage.Headers.Host = "smoke.test";

    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain("Hello, Smoke!");
  }

  public static async Task TrustedForwardedHostThroughIngress_Should_SelectThatHost()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");

    HttpResponseMessage httpResponseMessage = await PostStartPasskeyAuthentication(httpClient, host: null, forwardedHost: "not-allowed.example");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("Host not allowed");
  }

  public static async Task TrustedForwardedHostNamingAllowedRpIdThroughIngress_Should_SelectThatRpId()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");

    HttpResponseMessage httpResponseMessage = await PostStartPasskeyAuthentication(httpClient, host: "smoke.test", forwardedHost: "localhost");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await ReadRpId(httpResponseMessage)).ShouldBe("localhost");
  }

  public static async Task TrustedForwardedProtoAndHostThroughIngress_Should_RenderHttpsPublicOrigin()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/");
    httpRequestMessage.Headers.Accept.ParseAdd("text/html");
    httpRequestMessage.Headers.Add("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.Add("X-Forwarded-Host", "public.example.test");

    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    const string origin = "https://public.example.test/";
    const string image = "https://public.example.test/images/og-image.png";
    body.ShouldContain($"<meta property=\"og:url\" content=\"{origin}\" />");
    body.ShouldContain($"<meta property=\"og:image\" content=\"{image}\" />");
    body.ShouldContain($"<meta name=\"twitter:image\" content=\"{image}\" />");
    body.ShouldContain($"<link rel=\"canonical\" href=\"{origin}\" />");
  }

  private static async Task<HttpResponseMessage> PostStartPasskeyAuthentication(HttpClient httpClient, string? host, string forwardedHost)
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/api/identity/passkey/authenticate/options")
    {
      Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
    };
    if (host is not null)
    {
      httpRequestMessage.Headers.Host = host;
    }

    httpRequestMessage.Headers.Add("X-Forwarded-Host", forwardedHost);

    return await httpClient.SendAsync(httpRequestMessage);
  }

  private static async Task<string> ReadRpId(HttpResponseMessage httpResponseMessage)
  {
    using System.Text.Json.JsonDocument bodyJsonDocument = System.Text.Json.JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
    string optionsJson = bodyJsonDocument.RootElement.GetProperty("optionsJson").GetString()!;
    using System.Text.Json.JsonDocument optionsJsonDocument = System.Text.Json.JsonDocument.Parse(optionsJson);
    return optionsJsonDocument.RootElement.GetProperty("rpId").GetString()!;
  }
#if api

  public static async Task ApiRouteThroughIngress_Should_ReturnOk()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/api/weather-forecasts?Days=10");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
  }
#endif

  public static async Task IdentitySessionThroughIngress_Should_ReachWebServer()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/api/identity/session");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain("uthenticated");
  }

  public static async Task RolesThroughIngress_Should_ReachWebServerAndRequireAuth()
  {
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/api/admin/roles");

    httpResponseMessage.StatusCode.ShouldNotBe(HttpStatusCode.NotFound);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task RolesThroughIngress_Should_Forbidden_Given_MockPrincipal_WithoutAdminRole()
  {
    Guid principalId = Guid.NewGuid();
    HttpClient httpClient = DistributedApplication!.CreateHttpClient("ingress", "http");
    httpClient.DefaultRequestHeaders.Add("X-TimeWarp-Mock-Principal-Id", principalId.ToString());

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/api/admin/roles");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }
#endif
}

[TestTag("Unit")]
internal class GeneratedIngressRoutes_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GeneratedIngressRoutes_Given_>();

  public static Task WebServerApiRoutePrefixes_Should_CoverIdentityAndHello()
  {
    WebServerApiRoutePrefixes.All.ShouldContain("api/identity");
    WebServerApiRoutePrefixes.All.ShouldContain("api/hello");
    WebServerApiRoutePrefixes.All.ShouldContain("api/analytics");
    WebServerApiRoutePrefixes.All.ShouldNotContain("api/todo-items");
    return Task.CompletedTask;
  }
}
