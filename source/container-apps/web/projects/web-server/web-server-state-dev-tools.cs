#region Purpose
// Exports server-side TimeWarp.State action spans and posts the web-spa State manifest to the State
// DevTools inspector (Development only). The inspector is the State plugin in the app's DevTools
// host, resource timewarp-dev-tools.
#endregion

#region Design
// AddExport: ships server-side TimeWarp.State action spans (prerender and InteractiveServer
// circuits) to the State DevTools inspector, and posts the web-spa assembly's State manifest once
// at host start. Development only, and only when the AppHost set TIMEWARP_STATE_DEVTOOLS_ENDPOINT
// (the DevTools host's http endpoint, run mode). Production and every published target register
// nothing. Snapshots use StateJsonContext, then a reflection fallback: this is a non-trimmed server
// process and a failed snapshot never fails the action. The publisher posts once and does not retry;
// the AppHost waits for the DevTools host before web-server starts. TimeWarp.State.DevTools.Wasm
// has no manifest support, so only this host posts it.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class WebServerStateDevTools
{
  internal static void AddExport(IHostApplicationBuilder hostApplicationBuilder)
  {
    if (!hostApplicationBuilder.Environment.IsDevelopment()
      || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable)))
    {
      return;
    }

    hostApplicationBuilder.Services.AddTimeWarpStateTelemetry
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
    hostApplicationBuilder.Services.AddOpenTelemetry()
      .WithTracing
      (
        tracerProviderBuilder => tracerProviderBuilder
          .AddSource(TimeWarpStateTelemetry.ActivitySourceName)
          .AddTimeWarpStateDevToolsExporter()
      );
    hostApplicationBuilder.Services.AddTimeWarpStateDevToolsManifest
    (
      typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly
    );
  }
}
