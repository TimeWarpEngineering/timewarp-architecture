namespace TimeWarp.Architecture.Testing;

#region Purpose
// C-create factory: builds correctly ordered, per-class-owned in-proc host graphs for Jaribu tests.
#endregion

#region Design
// Replaces the implicit Fixie DI graph (AddSingleton hosts + ctor injection) with explicit
// Create* methods. Each call constructs NEW hosts —
// never process-static, never refcounted. Ordering:
// Api-only: Api (InProcTestPorts.ApiPort)
// Web-only: Web https + http (InProcTestPorts.WebPort / WebHttpPort)
// Web+Api: Api first (BFF HttpClient bases → ApiHostUrl), then Web
// Web+Yarp: Web, then Yarp
// Full: Api, Web, then Yarp (Yarp depends on the others for DI identity only)
// Ports come from InProcTestPorts (TIMEWARP_TEST_PORT_BASE, else a per-checkout derived base).
// Port preflight fails with a teaching error (port, base provenance, override variable) so
// parallel/leaked hosts are obvious; it never moves a port, because child processes must agree.
// Per-host Action<IServiceCollection> runs after each host's built-in test wiring
// (Web already registers MockAccessTokenProvider).
// Host constructors start Kestrel synchronously; async methods still use await for dispose
// rollback and a consistent SetupOnce await shape.
// Per-family conditional-compilation guards:
// same reasoning as HostGraph — this file ships unconditionally, so each Create* method that
// names a family-specific type must be guarded to the family combination it needs.
// EnsureYarpPortsAreFree is web && yarp: its only callers (CreateWebApiYarpAsync,
// CreateWebYarpAsync) need web, so a yarp-only guard leaves it unused under --web false (RCS1213).
// Each guarded block opens with its own blank line so stripped regions never leave two (IDE2000).
// CreateWebAsync: added because web-server-integration-tests' 19 classes
// (21 call sites) all call CreateWebWithApiAsync but NONE of them actually touch Graph.Api or
// any Api-backed HttpClient (verified: zero `.Api` references, zero HttpClient/ApiServiceName
// usage in the handlers under test — admin/roles, analytics/track-event, hello, identity are
// all self-contained in Web.Server). The suite inherited "boot everything" from the pre-migration
// Fixie convention (findings §1: the old "AspiredApp" fixture built the full distributed app for
// every consumer regardless of need), not from a real Api dependency. Call sites now branch on
// the api template flag (CreateWebWithApiAsync when present, CreateWebAsync otherwise, guarded
// via the api-flag conditional-compilation directive pair) so `--api false` degrades to a
// Web-only host instead of failing to compile (CS0117 x21) — this preserves current behavior
// when api is present (still boots both, matching the reviewed/shipped topology) while adding
// the web-only compile+run coverage the Fixie-era suite always had.
// EnsurePortIsFree: No IPv6 loopback on this host, so nothing can hold the port there.
#endregion

public static class HostGraphFactory
{
#if(api)
  public static async Task<HostGraph> CreateApiAsync(Action<IServiceCollection>? configureApi = null)
  {
    EnsurePortIsFree(ApiTestServerApplication.ApiPort, "Api.Server (ApiTestServerApplication)");
    ApiTestServerApplication apiTestServerApplication = new(configureApi);
    await Task.CompletedTask.ConfigureAwait(false);
    return new HostGraph { ApiTestServerApplication = apiTestServerApplication };
  }
#endif
#if(web)

  public static async Task<HostGraph> CreateWebAsync
  (
    Action<IServiceCollection>? configureWeb = null,
    IReadOnlyDictionary<string, string?>? serviceEndpoints = null
  )
  {
    EnsureWebPortsAreFree();
    WebTestServerApplication webTestServerApplication = new(configureWeb, serviceEndpoints);
    await Task.CompletedTask.ConfigureAwait(false);
    return new HostGraph { WebTestServerApplication = webTestServerApplication };
  }
#endif
#if(web && api)

  public static async Task<HostGraph> CreateWebWithApiAsync
  (
    Action<IServiceCollection>? configureApi = null,
    Action<IServiceCollection>? configureWeb = null
  )
  {
    EnsurePortIsFree(ApiTestServerApplication.ApiPort, "Api.Server (ApiTestServerApplication)");
    EnsureWebPortsAreFree();

    ApiTestServerApplication apiTestServerApplication = new(configureApi);
    try
    {
      WebTestServerApplication webTestServerApplication = new(configureWeb);
      await Task.CompletedTask.ConfigureAwait(false);
      return new HostGraph { ApiTestServerApplication = apiTestServerApplication, WebTestServerApplication = webTestServerApplication };
    }
    catch
    {
      await apiTestServerApplication.DisposeAsync().ConfigureAwait(false);
      throw;
    }
  }
#endif
#if(web && api && yarp)

  public static async Task<HostGraph> CreateWebApiYarpAsync
  (
    Action<IServiceCollection>? configureApi = null,
    Action<IServiceCollection>? configureWeb = null,
    Action<IServiceCollection>? configureYarp = null
  )
  {
    EnsurePortIsFree(ApiTestServerApplication.ApiPort, "Api.Server (ApiTestServerApplication)");
    EnsureWebPortsAreFree();
    EnsureYarpPortsAreFree();

    ApiTestServerApplication apiTestServerApplication = new(configureApi);
    WebTestServerApplication? webTestServerApplication = null;
    try
    {
      webTestServerApplication = new(configureWeb);
      YarpTestServerApplication yarpTestServerApplication = new(webTestServerApplication, apiTestServerApplication, configureYarp);
      await Task.CompletedTask.ConfigureAwait(false);
      return new HostGraph { ApiTestServerApplication = apiTestServerApplication, WebTestServerApplication = webTestServerApplication, YarpTestServerApplication = yarpTestServerApplication };
    }
    catch
    {
      if (webTestServerApplication is not null)
        await webTestServerApplication.DisposeAsync().ConfigureAwait(false);
      await apiTestServerApplication.DisposeAsync().ConfigureAwait(false);
      throw;
    }
  }
#endif
#if(web && yarp)

  public static async Task<HostGraph> CreateWebYarpAsync
  (
    Action<IServiceCollection>? configureWeb = null,
    Action<IServiceCollection>? configureYarp = null
  )
  {
    EnsureWebPortsAreFree();
    EnsureYarpPortsAreFree();

    WebTestServerApplication webTestServerApplication = new(configureWeb);
    try
    {
      YarpTestServerApplication yarpTestServerApplication = new(webTestServerApplication, configureServices: configureYarp);
      await Task.CompletedTask.ConfigureAwait(false);
      return new HostGraph { WebTestServerApplication = webTestServerApplication, YarpTestServerApplication = yarpTestServerApplication };
    }
    catch
    {
      await webTestServerApplication.DisposeAsync().ConfigureAwait(false);
      throw;
    }
  }
#endif
#if(web && yarp)

  private static void EnsureYarpPortsAreFree()
  {
    EnsurePortIsFree(YarpTestServerApplication.YarpPort, "Yarp (YarpTestServerApplication)");
    EnsurePortIsFree(YarpTestServerApplication.YarpHttpPort, "Yarp HTTP (YarpTestServerApplication)");
  }
#endif
#if(web)

  private static void EnsureWebPortsAreFree()
  {
    EnsurePortIsFree(WebTestServerApplication.WebPort, "Web.Server (WebTestServerApplication)");
    EnsurePortIsFree(WebTestServerApplication.WebHttpPort, "Web.Server HTTP (WebTestServerApplication)");
  }
#endif

  public static void EnsurePortIsFree(int port, string hostLabel)
  {
    EnsurePortIsFree(IPAddress.Loopback, port, hostLabel, required: true);
    if (Socket.OSSupportsIPv6)
      EnsurePortIsFree(IPAddress.IPv6Loopback, port, hostLabel, required: false);
  }

  private static void EnsurePortIsFree(IPAddress ipAddress, int port, string hostLabel, bool required)
  {
    try
    {
      using TcpListener tcpListener = new(ipAddress, port);
      tcpListener.Start();
      tcpListener.Stop();
    }
    catch (SocketException socketException) when (!required && socketException.SocketErrorCode == SocketError.AddressNotAvailable)
    {
    }
    catch (SocketException exceptionSocketException)
    {
      throw new InvalidOperationException(PortInUseMessage(port, hostLabel, InProcTestPorts.Describe()), exceptionSocketException);
    }
  }

  public static string PortInUseMessage(int port, string hostLabel, string baseDescription) =>
    $"In-proc test port {port} for {hostLabel} is already in use ({baseDescription}). " +
    "Stop the other process (or finish its CleanUpOnce/DisposeAsync), or set " +
    $"{InProcTestPorts.EnvironmentVariableName} to a free base (the set spans base..base+{InProcTestPorts.PortSpan}). " +
    "`dev test` gives each concurrently running test project its own base; " +
    "within a project each Jaribu class must own and dispose its HostGraph (C-create).";
}
