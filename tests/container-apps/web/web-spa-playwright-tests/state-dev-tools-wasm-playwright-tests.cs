#region Purpose
// Browser proof: WebAssembly store actions reach a State DevTools inspector as
// timewarp.state.runtime=wasm spans in a Debug build, and a Release build never asks for the inspector.
#endregion

#region Design
// No AppHost (workers must not start one). A stand-in inspector runs in this process: Kestrel on a
// free loopback port with the real inspector's ingest contract, POST /ingest/spans behind a CORS
// policy that allows only the web host's origin and the Content-Type header. The test sets
// TIMEWARP_STATE_DEVTOOLS_ENDPOINT to that origin, the variable WithTimeWarpStateDevTools sets on
// web-server in run mode, and clears it afterwards. The in-proc web host runs as Development, so
// MapTimeWarpStateDevToolsClientConfig serves GET /_timewarp/state-devtools from that variable.
// The browser context sends no extra headers: a custom header on the cross-origin post would need
// its own CORS allowance, which the real inspector does not grant.
// The WASM exporter is Debug-only (package reference and call), and dev test builds Release. The
// fact reads web-spa's AssemblyConfiguration, not a preprocessor symbol (DEBUG is not a template
// symbol). Debug: a span stamped runtime=wasm and render=interactive with a state action must arrive
// (the inspector's live row; ApplicationState's init is the first). Release: the browser
// must not request the discovery route or any DevTools.Wasm asset, and nothing must arrive. Both
// configurations check the discovery route itself.
// Browser_Should_ExportWasmStoreSpans_OnlyInDebug: the Release branch waits the same window the
// Debug branch waits, so a late exporter would still show up.
#endregion

namespace StateDevToolsWasmPlaywright_;

internal class StateDevToolsWasm_Given_InspectorEndpoint
{
  private const string EndpointVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";
  private const string DiscoveryPath = "/_timewarp/state-devtools";
  private const string IngestPath = "/ingest/spans";
  private const string RuntimeAttribute = "timewarp.state.runtime";
  private const string ActionAttribute = "timewarp.state.action";
  private const string RenderAttribute = "timewarp.state.render";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<StateDevToolsWasm_Given_InspectorEndpoint>();

  public static async Task Browser_Should_ExportWasmStoreSpans_OnlyInDebug()
  {
    string webOrigin = new Uri(InProcTestPorts.WebHostUrl).GetLeftPart(UriPartial.Authority);
    await using StandInInspector standInInspector = await StandInInspector.StartAsync(webOrigin);
    string? previous = Environment.GetEnvironmentVariable(EndpointVariable);
    Environment.SetEnvironmentVariable(EndpointVariable, standInInspector.Origin);
    try
    {
      await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync();
      PlaywrightBrowserSession playwrightBrowserSession = await PlaywrightBrowserSession.GetAsync();

      await AssertDiscoveryRouteAsync(playwrightBrowserSession.Playwright, standInInspector.Origin);

      await using IBrowserContext browserContext = await playwrightBrowserSession.Inner.NewContextAsync(new BrowserNewContextOptions
      {
        IgnoreHTTPSErrors = true,
        Locale = "en-US",
      });
      ConcurrentQueue<string> requestUrlsConcurrentQueue = new();
      browserContext.Request += (_, request) => requestUrlsConcurrentQueue.Enqueue(request.Url);

      IPage page = await browserContext.NewPageAsync();
      await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 120_000 });
      await page.WaitForFunctionAsync(
        "() => { const e = document.querySelector('[data-qa=RenderMode]'); return e && e.dataset.mode !== 'Static'; }",
        null,
        new PageWaitForFunctionOptions { Timeout = 120_000 });

      if (IsWebSpaDebugBuild())
      {
        JsonElement span = await WaitForWasmSpanAsync(standInInspector, TimeSpan.FromSeconds(30));
        Console.WriteLine($"[335-002] wasm span from the browser: {span}");
        JsonElement attributes = span.GetProperty("Attributes");
        attributes.GetProperty(ActionAttribute).GetString().ShouldNotBeNullOrWhiteSpace();
        attributes.GetProperty(RenderAttribute).GetString().ShouldBe("interactive");
        requestUrlsConcurrentQueue.ShouldContain(url => url.Contains(DiscoveryPath, StringComparison.Ordinal));
      }
      else
      {
        await Task.Delay(TimeSpan.FromSeconds(5));
        requestUrlsConcurrentQueue.ShouldNotContain(url => url.Contains(DiscoveryPath, StringComparison.Ordinal),
          "a Release WASM bundle asked for the DevTools inspector");
        requestUrlsConcurrentQueue.ShouldNotContain(url => url.Contains("DevTools.Wasm", StringComparison.OrdinalIgnoreCase),
          "a Release WASM bundle loaded TimeWarp.State.DevTools.Wasm");
        standInInspector.DocumentsConcurrentQueue.ShouldBeEmpty("a Release WASM bundle posted spans to the inspector");
      }
    }
    finally
    {
      Environment.SetEnvironmentVariable(EndpointVariable, previous);
    }
  }

  private static bool IsWebSpaDebugBuild() =>
    string.Equals(
      typeof(TimeWarp.Architecture.Web.Spa.Program).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration,
      "Debug",
      StringComparison.Ordinal);

  private static async Task AssertDiscoveryRouteAsync(IPlaywright playwright, string expectedOrigin)
  {
    await using IAPIRequestContext apiRequestContext = await playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
    {
      IgnoreHTTPSErrors = true,
    });
    IAPIResponse apiResponse = await apiRequestContext.GetAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + DiscoveryPath);
    apiResponse.Status.ShouldBe(200, $"GET {DiscoveryPath}");
    using JsonDocument bodyJsonDocument = JsonDocument.Parse(await apiResponse.TextAsync());
    bodyJsonDocument.RootElement.GetProperty("endpoint").GetString().ShouldBe(expectedOrigin);
  }

  private static async Task<JsonElement> WaitForWasmSpanAsync(StandInInspector standInInspector, TimeSpan timeout)
  {
    DateTime deadline = DateTime.UtcNow + timeout;
    while (DateTime.UtcNow < deadline)
    {
      foreach (string document in standInInspector.DocumentsConcurrentQueue)
      {
        using JsonDocument parsedJsonDocument = JsonDocument.Parse(document);
        foreach (JsonElement span in parsedJsonDocument.RootElement.GetProperty("Spans").EnumerateArray())
        {
          if (span.TryGetProperty("Attributes", out JsonElement attributes)
            && attributes.TryGetProperty(RuntimeAttribute, out JsonElement runtime)
            && runtime.GetString() == "wasm")
          {
            return span.Clone();
          }
        }
      }

      await Task.Delay(250);
    }

    throw new ShouldAssertException(
      $"No span with {RuntimeAttribute}=wasm reached the inspector within {timeout}. Documents: {standInInspector.DocumentsConcurrentQueue.Count}");
  }

  private sealed class StandInInspector : IAsyncDisposable
  {
    private const string PolicyName = "ingest";
    private readonly WebApplication WebApplication;

    private StandInInspector(WebApplication webApplication, string origin)
    {
      WebApplication = webApplication;
      Origin = origin;
    }

    public string Origin { get; }

    public ConcurrentQueue<string> DocumentsConcurrentQueue { get; } = new();

    public static async Task<StandInInspector> StartAsync(string allowedOrigin)
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateSlimBuilder();
      webApplicationBuilder.WebHost.UseUrls("http://127.0.0.1:0");
      webApplicationBuilder.Services.AddCors(options => options.AddPolicy(PolicyName, policy => policy
        .WithOrigins(allowedOrigin)
        .WithMethods(HttpMethods.Post)
        .WithHeaders("Content-Type")));
      WebApplication webApplication = webApplicationBuilder.Build();
      webApplication.UseCors();

      StandInInspector? standInInspector = null;
      webApplication.MapPost(IngestPath, async (HttpRequest request) =>
      {
        using StreamReader streamReader = new(request.Body);
        standInInspector!.DocumentsConcurrentQueue.Enqueue(await streamReader.ReadToEndAsync());
        return Results.Accepted();
      }).RequireCors(PolicyName);

      await webApplication.StartAsync();
      string address = webApplication.Services.GetRequiredService<IServer>().Features
        .Get<IServerAddressesFeature>()!.Addresses.Single();
      standInInspector = new StandInInspector(webApplication, new Uri(address).GetLeftPart(UriPartial.Authority));
      return standInInspector;
    }

    public async ValueTask DisposeAsync()
    {
      await WebApplication.StopAsync();
      await WebApplication.DisposeAsync();
    }
  }
}
