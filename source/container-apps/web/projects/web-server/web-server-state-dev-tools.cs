#region Purpose
// Exports server-side TimeWarp.State action spans to the State DevTools inspector (Development only).
// The inspector is the State plugin in the app's DevTools host, resource timewarp-dev-tools.
#endregion

#region Design
// Task 335-001: AddExport adds the TimeWarp.State ActivitySource and the DevTools
// exporter to tracing in Development when the AppHost published TIMEWARP_STATE_DEVTOOLS_ENDPOINT.
// It covers server-side stores (prerender, InteractiveServer). Snapshots resolve type info from the
// web-spa StateJsonContext first (task 484, TWS0013) and fall back to reflection for a state it does
// not list.
// AddExport: ships server-side TimeWarp.State action spans (prerender and InteractiveServer
// circuits) to the State DevTools inspector. Development only, and only when the AppHost set
// TIMEWARP_STATE_DEVTOOLS_ENDPOINT (the DevTools host's http endpoint, run mode, task 597). Production and every
// published target register nothing. Snapshots use StateJsonContext, then a reflection fallback:
// this is a non-trimmed server process and a failed snapshot never fails the action.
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
      options =>
      {
        options.IncludeSnapshots = true;
        options.JsonSerializerOptions =
          new JsonSerializerOptions(JsonSerializerDefaults.Web)
          {
            TypeInfoResolver = JsonTypeInfoResolver.Combine(StateJsonContext.Default, new DefaultJsonTypeInfoResolver()),
          };
      }
    );
    hostApplicationBuilder.Services.AddOpenTelemetry()
      .WithTracing
      (
        tracing => tracing
          .AddSource(TimeWarpStateTelemetry.ActivitySourceName)
          .AddTimeWarpStateDevToolsExporter()
      );
  }
}
