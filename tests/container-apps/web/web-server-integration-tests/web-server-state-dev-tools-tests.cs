#region Purpose
// Prove WebServerStateDevTools registers the State manifest publisher only in Development when the
// DevTools endpoint is set, and that the web-spa assembly carries a State manifest with at least
// one state.
#endregion

#region Design
// Host-free: a HostApplicationBuilder with DisableDefaults, the same AddExport call the host uses.
// The publisher is DevToolsManifestPublisher, registered as IHostedService. The host is Built and
// not Started, so the publisher never POSTs. Endpoint isolation uses a lock and restores the
// previous TIMEWARP_STATE_DEVTOOLS_ENDPOINT value. FromAssembly reads StateManifestAttribute on
// web-spa; a missing attribute or empty States list means the State source generator did not emit
// a manifest for that assembly.
#endregion

namespace WebServerStateDevTools_;

internal class AddExport_Given_
{
  private const string DevToolsEndpoint = "http://127.0.0.1:9";
  private static readonly object EndpointVariableLock = new();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AddExport_Given_>();

  public static Task Development_WithEndpoint_Should_RegisterManifestPublisher()
  {
    WithEndpointVariable
    (
      DevToolsEndpoint,
      () => ManifestPublisherCount(Environments.Development).ShouldBe(1)
    );
    return Task.CompletedTask;
  }

  public static Task Development_WithoutEndpoint_Should_NotRegisterManifestPublisher()
  {
    WithEndpointVariable
    (
      null,
      () => ManifestPublisherCount(Environments.Development).ShouldBe(0)
    );
    return Task.CompletedTask;
  }

  public static Task Production_WithEndpoint_Should_NotRegisterManifestPublisher()
  {
    WithEndpointVariable
    (
      DevToolsEndpoint,
      () => ManifestPublisherCount(Environments.Production).ShouldBe(0)
    );
    return Task.CompletedTask;
  }

  public static Task WebSpaAssembly_Should_CarryStateManifestWithAtLeastOneState()
  {
    TimeWarp.State.StateManifest stateManifest = TimeWarp.State.StateManifest.FromAssembly
    (
      typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly
    ).ShouldNotBeNull();
    stateManifest.States.ShouldNotBeEmpty();
    return Task.CompletedTask;
  }

  private static int ManifestPublisherCount(string environmentName)
  {
    HostApplicationBuilder hostApplicationBuilder = Host.CreateApplicationBuilder
    (
      new HostApplicationBuilderSettings
      {
        EnvironmentName = environmentName,
        DisableDefaults = true,
      }
    );
    WebServerStateDevTools.AddExport(hostApplicationBuilder);
    using IHost host = hostApplicationBuilder.Build();
    return host.Services.GetServices<IHostedService>()
      .OfType<TimeWarp.State.DevTools.Export.DevToolsManifestPublisher>()
      .Count();
  }

  private static void WithEndpointVariable(string? value, Action action)
  {
    lock (EndpointVariableLock)
    {
      string? previous = Environment.GetEnvironmentVariable
      (
        TimeWarp.State.DevTools.Export.TimeWarpStateDevToolsExport.EndpointEnvironmentVariable
      );
      Environment.SetEnvironmentVariable
      (
        TimeWarp.State.DevTools.Export.TimeWarpStateDevToolsExport.EndpointEnvironmentVariable,
        value
      );
      try
      {
        action();
      }
      finally
      {
        Environment.SetEnvironmentVariable
        (
          TimeWarp.State.DevTools.Export.TimeWarpStateDevToolsExport.EndpointEnvironmentVariable,
          previous
        );
      }
    }
  }
}
