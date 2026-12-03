#region Purpose
// Shared service wiring (OpenTelemetry, health checks, service discovery, HTTP resilience) every ContainerApp calls.
#endregion

#region Design
// Mirrors the stock Aspire ServiceDefaults template — deviations (including reformatting) are avoided so
// upgrades can be diffed against upstream; put repo-specific behavior in the service projects instead.
// Kept in the Microsoft.Extensions.Hosting namespace, as upstream does, so callers need no extra using.
// OTLP export activates only when Aspire injects OTEL_EXPORTER_OTLP_ENDPOINT; alternative exporters
// (Prometheus, Azure Monitor) stay as commented opt-ins requiring extra packages.
// AddMeter(AnalyticsMeters.MeterName) is a deliberate deviation: this project must register
// the analytics meter for OTLP export without referencing a web feature. The name constant lives
// in TimeWarp.Foundation.Configuration (same home as ServiceNames).
// AddSource/AddMeter(GenAiTelemetry) is the GenAI deviation. Microsoft.Extensions.AI
// 11.0.1 UseOpenTelemetry uses sourceName for both the ActivitySource and the Meter. The package
// default is Experimental.Microsoft.Extensions.AI. The chat factory passes GenAiTelemetry.SourceName,
// and both signals are registered here. The constant lives beside AnalyticsMeters.
// AddLogRedaction is the second deliberate deviation: it lives in its own file
// (log-redaction-extensions.cs) so this one stays diffable; AddServiceDefaults calls it first.
// MapDefaultEndpoints is the third deliberate deviation: upstream maps /health and
// /alive only in Development. Here /alive is mapped in EVERY environment because the ingress
// health route (IngressPaths.WebServerAlivePath) targets web-server's /alive, and a probe path
// that 404s outside Development is no probe. Security reasoning: /alive runs only checks tagged
// "live" (the constant "self" check), so it is cheap, touches no dependency, and cannot be used
// to load a database or downstream service. It is anonymous by design and uses the default
// response writer, which writes only the aggregate status text ("Healthy") — no check names,
// descriptions, exception text, or dependency state. Do not add a custom ResponseWriter or a
// dependency check tagged "live". /health (every check, including dependency checks) stays
// Development-only. Paths are HealthEndpointPaths constants.
// TryAddSecondaryOtlpExporters is the fourth deliberate deviation: it lives in
// secondary-otlp-exporter.cs so this file stays diffable. When that call returns true the secondary
// collector is active and this method must not call UseOtlpExporter. OpenTelemetry 1.21 throws
// NotSupportedException if UseOtlpExporter and AddOtlpExporter are both registered. The sibling
// registers per-signal primary exporters and secondary-traces, secondary-metrics, and
// secondary-logs. An unset secondary endpoint leaves the UseOtlpExporter call below unchanged.
// AddOpenTelemetryExporters: An active secondary collector registers per-signal exporters itself
// (secondary-otlp-exporter.cs). UseOtlpExporter and AddOtlpExporter cannot both be registered.
// AddDefaultHealthChecks: Add a default liveness check to ensure app is responsive
// MapDefaultEndpoints: Only health checks tagged with the "live" tag must pass for app to be
// considered alive. Every environment, anonymous, status text only (
// MapDefaultEndpoints: Dependency checks stay Development-only (
// MapDefaultEndpoints: All health checks must pass for app to be considered ready to accept traffic
// after starting
#endregion

namespace Microsoft.Extensions.Hosting;

public static class Extensions
{
  public static IHostApplicationBuilder AddServiceDefaults(this IHostApplicationBuilder builder)
  {
    builder.AddLogRedaction();

    builder.ConfigureOpenTelemetry();

    builder.AddDefaultHealthChecks();

    builder.Services.AddServiceDiscovery();

    builder.Services.ConfigureHttpClientDefaults(http =>
    {
      http.AddStandardResilienceHandler();

      http.AddServiceDiscovery();
    });

    return builder;
  }

  public static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
  {
    builder.Logging.AddOpenTelemetry(logging =>
    {
      logging.IncludeFormattedMessage = true;
      logging.IncludeScopes = true;
    });

    builder.Services.AddOpenTelemetry()
        .WithMetrics(metrics =>
        {
          metrics.AddAspNetCoreInstrumentation()
                  .AddHttpClientInstrumentation()
                  .AddRuntimeInstrumentation()
                  .AddMeter(TimeWarp.Foundation.Configuration.AnalyticsMeters.MeterName)
                  .AddMeter(TimeWarp.Foundation.Configuration.GenAiTelemetry.MeterName);
        })
        .WithTracing(tracing =>
        {
          tracing.AddAspNetCoreInstrumentation()
                  .AddHttpClientInstrumentation()
                  .AddSource(TimeWarp.Foundation.Configuration.GenAiTelemetry.SourceName);
        });

    builder.AddOpenTelemetryExporters();

    return builder;
  }

  private static IHostApplicationBuilder AddOpenTelemetryExporters(this IHostApplicationBuilder builder)
  {
    if (!builder.TryAddSecondaryOtlpExporters())
    {
      bool useOtlpExporter = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

      if (useOtlpExporter)
      {
        builder.Services.AddOpenTelemetry().UseOtlpExporter();
      }
    }

    return builder;
  }

  public static IHostApplicationBuilder AddDefaultHealthChecks(this IHostApplicationBuilder builder)
  {
    builder.Services.AddHealthChecks()
        .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

    return builder;
  }

  public static WebApplication MapDefaultEndpoints(this WebApplication app)
  {
    app.MapHealthChecks(TimeWarp.Foundation.Configuration.HealthEndpointPaths.Alive, new HealthCheckOptions
    {
      Predicate = r => r.Tags.Contains("live")
    }).AllowAnonymous();

    if (app.Environment.IsDevelopment())
    {
      app.MapHealthChecks(TimeWarp.Foundation.Configuration.HealthEndpointPaths.Health);

    }

    return app;
  }
}
