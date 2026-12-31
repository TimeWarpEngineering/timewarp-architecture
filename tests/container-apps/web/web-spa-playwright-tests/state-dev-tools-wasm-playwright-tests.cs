#region Purpose
// Browser proof: WebAssembly store actions reach the State DevTools inspector (the
// TimeWarp.DevTools.State plugin the app's DevTools host registers) as timewarp.state.runtime=wasm
// entries in a Debug build, and a Release build never asks for the inspector.
#endregion

#region Design
// No AppHost (workers must not start one). The real State plugin runs in this process: Kestrel on a
// free loopback port, StatePlugin's own ConfigureServices and MapEndpoints (the calls the shell's
// AddTimeWarpDevTools and MapTimeWarpDevTools make for the DevTools host), Development, and the
// plugin's CORS key TimeWarp:State:DevTools:CorsOrigins set to the web host's origin, the job
// TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS does in run mode. The shell itself is not hosted: the fact
// is the ingest contract, and the inspector page is the DevTools host's (ingress smoke, task 597).
// The test sets TIMEWARP_STATE_DEVTOOLS_ENDPOINT to that origin, the variable the AppHost sets on
// web-server in run mode, and clears it afterwards. The in-proc web host runs as Development, so
// MapTimeWarpStateDevToolsClientConfig serves GET /_timewarp/state-devtools from that variable.
// The browser context sends no extra headers: a custom header on the cross-origin post would need
// its own CORS allowance, which the plugin does not grant.
// The WASM exporter is Debug-only (package reference and call), and dev test builds Release. The
// fact reads web-spa's AssemblyConfiguration, not a preprocessor symbol (DEBUG is not a template
// symbol). Debug: an InspectorLog entry with runtime wasm and render interactive and a state action
// must arrive (the inspector's live row; ApplicationState's init is the first). Release: the browser
// must not request the discovery route or any DevTools.Wasm asset, and the log must stay empty.
// Both configurations check the discovery route itself.
// Browser_Should_ExportWasmStoreSpans_OnlyInDebug: the Release branch waits the same window the
// Debug branch waits, so a late exporter would still show up.
#endregion

namespace StateDevToolsWasmPlaywright_;

internal class StateDevToolsWasm_Given_InspectorEndpoint
{
  private const string EndpointVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";
  private const string DiscoveryPath = "/_timewarp/state-devtools";
  private const string WasmRuntime = "wasm";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<StateDevToolsWasm_Given_InspectorEndpoint>();

  public static async Task Browser_Should_ExportWasmStoreSpans_OnlyInDebug()
  {
    string webOrigin = new Uri(InProcTestPorts.WebHostUrl).GetLeftPart(UriPartial.Authority);
    await using StatePluginHost statePluginHost = await StatePluginHost.StartAsync(webOrigin);
    string? previous = Environment.GetEnvironmentVariable(EndpointVariable);
    Environment.SetEnvironmentVariable(EndpointVariable, statePluginHost.Origin);
    try
    {
      await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync();
      PlaywrightBrowserSession playwrightBrowserSession = await PlaywrightBrowserSession.GetAsync();

      await AssertDiscoveryRouteAsync(playwrightBrowserSession.Playwright, statePluginHost.Origin);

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
        ActionLogEntry actionLogEntry = await WaitForWasmEntryAsync(statePluginHost.InspectorLog, TimeSpan.FromSeconds(30));
        Console.WriteLine($"[597] wasm entry in the State plugin: {actionLogEntry.ActionName} {actionLogEntry.StateTypeName} render={actionLogEntry.RenderKind}");
        actionLogEntry.ActionName.ShouldNotBeNullOrWhiteSpace();
        actionLogEntry.RenderKind.ShouldBe(TimeWarp.DevTools.State.Features.Inspector.RenderKind.Interactive);
        requestUrlsConcurrentQueue.ShouldContain(url => url.Contains(DiscoveryPath, StringComparison.Ordinal));
      }
      else
      {
        await Task.Delay(TimeSpan.FromSeconds(5));
        requestUrlsConcurrentQueue.ShouldNotContain(url => url.Contains(DiscoveryPath, StringComparison.Ordinal),
          "a Release WASM bundle asked for the DevTools inspector");
        requestUrlsConcurrentQueue.ShouldNotContain(url => url.Contains("DevTools.Wasm", StringComparison.OrdinalIgnoreCase),
          "a Release WASM bundle loaded TimeWarp.State.DevTools.Wasm");
        statePluginHost.InspectorLog.Snapshot().ShouldBeEmpty("a Release WASM bundle posted spans to the inspector");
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

  private static async Task<ActionLogEntry> WaitForWasmEntryAsync(InspectorLog inspectorLog, TimeSpan timeout)
  {
    DateTime deadline = DateTime.UtcNow + timeout;
    while (DateTime.UtcNow < deadline)
    {
      ActionLogEntry? actionLogEntry = inspectorLog.Snapshot()
        .FirstOrDefault(actionLogEntry => string.Equals(actionLogEntry.Runtime, WasmRuntime, StringComparison.Ordinal));
      if (actionLogEntry is not null)
      {
        return actionLogEntry;
      }

      await Task.Delay(250);
    }

    throw new ShouldAssertException(
      $"No entry with runtime {WasmRuntime} reached the State plugin within {timeout}. Entries: {inspectorLog.Snapshot().Count}");
  }

  private sealed class StatePluginHost : IAsyncDisposable
  {
    private readonly WebApplication WebApplication;

    private StatePluginHost(WebApplication webApplication, string origin)
    {
      WebApplication = webApplication;
      Origin = origin;
      InspectorLog = webApplication.Services.GetRequiredService<InspectorLog>();
    }

    public string Origin { get; }

    public InspectorLog InspectorLog { get; }

    public static async Task<StatePluginHost> StartAsync(string allowedOrigin)
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
      {
        EnvironmentName = Environments.Development,
      });
      webApplicationBuilder.WebHost.UseUrls("http://127.0.0.1:0");
      webApplicationBuilder.Configuration[DevToolsIngestCors.OriginsConfigurationKey] = allowedOrigin;
      StatePlugin statePlugin = new();
      statePlugin.ConfigureServices(webApplicationBuilder.Services);
      WebApplication webApplication = webApplicationBuilder.Build();
      DevToolsIngestCors.IsEnabled(webApplication.Services).ShouldBeTrue("the State plugin's ingest CORS is off");
      statePlugin.MapEndpoints(webApplication);

      await webApplication.StartAsync();
      string address = webApplication.Services.GetRequiredService<IServer>().Features
        .Get<IServerAddressesFeature>()!.Addresses.Single();
      return new StatePluginHost(webApplication, new Uri(address).GetLeftPart(UriPartial.Authority));
    }

    public async ValueTask DisposeAsync()
    {
      await WebApplication.StopAsync();
      await WebApplication.DisposeAsync();
    }
  }
}
