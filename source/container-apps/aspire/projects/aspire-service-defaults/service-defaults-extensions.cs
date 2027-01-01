#region Purpose
// Shared service wiring (OpenTelemetry, health checks, service discovery, HTTP resilience) every ContainerApp calls.
#endregion

#region Design
// A server can commit a write before returning an error or timing out. Retrying it can create a second
// role or feedback item. Keep standard retries for safe methods only.
// Mirrors the stock Aspire ServiceDefaults template — deviations (including reformatting) are avoided so
// upgrades can be diffed against upstream; put repo-specific behavior in the service projects instead.
// Kept in the Microsoft.Extensions.Hosting namespace, as upstream does, so callers need no extra using.
// OTLP export activates only when Aspire injects OTEL_EXPORTER_OTLP_ENDPOINT; alternative exporters
// (Prometheus, Azure Monitor) are opt-in and need their packages.
// Prometheus: OpenTelemetry.Exporter.Prometheus.AspNetCore, then WithMetrics AddPrometheusExporter
// and MapPrometheusScrapingEndpoint. Azure Monitor: Azure.Monitor.OpenTelemetry.AspNetCore, then
// UseAzureMonitor. gRPC client spans: OpenTelemetry.Instrumentation.GrpcNetClient, then
// AddGrpcClientInstrumentation.
// AddMeter(AnalyticsMeters.MeterName) is a deliberate deviation: this project must register
// the analytics meter for OTLP export without referencing a web feature. The name constant lives
// in TimeWarp.Foundation.Configuration (same home as ServiceNames).
// AddSource/AddMeter(GenAiTelemetry) is the GenAI deviation. Microsoft.Extensions.AI
// 11.0.1 UseOpenTelemetry uses sourceName for both the ActivitySource and the Meter. The package
// default is Experimental.Microsoft.Extensions.AI. The chat factory passes GenAiTelemetry.SourceName,
// and both signals are registered here. The constant lives beside AnalyticsMeters.
// The type name is ServiceDefaultsExtensions. A type named Extensions collides with the
// Extensions namespace (CA1724). Callers still import Microsoft.Extensions.Hosting and call
// AddServiceDefaults and MapDefaultEndpoints; they do not name the type.
// Each public method validates its builder or application with ArgumentNullException.ThrowIfNull.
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
#endregion

namespace Microsoft.Extensions.Hosting;

public static class ServiceDefaultsExtensions
{
  public static IHostApplicationBuilder AddServiceDefaults(this IHostApplicationBuilder hostApplicationBuilder)
  {
    ArgumentNullException.ThrowIfNull(hostApplicationBuilder);

    hostApplicationBuilder.AddLogRedaction();

    hostApplicationBuilder.ConfigureOpenTelemetry();

    hostApplicationBuilder.AddDefaultHealthChecks();

    hostApplicationBuilder.Services.AddServiceDiscovery();

    hostApplicationBuilder.Services.ConfigureHttpClientDefaults(httpClientBuilder =>
    {
      httpClientBuilder.AddStandardResilienceHandler(httpStandardResilienceOptions =>
      {
#pragma warning disable EXTEXP0001
        httpStandardResilienceOptions.Retry.DisableForUnsafeHttpMethods();
#pragma warning restore EXTEXP0001
      });

      httpClientBuilder.AddServiceDiscovery();
    });

    return hostApplicationBuilder;
  }

  public static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder hostApplicationBuilder)
  {
    ArgumentNullException.ThrowIfNull(hostApplicationBuilder);

    hostApplicationBuilder.Logging.AddOpenTelemetry(openTelemetryLoggerOptions =>
    {
      openTelemetryLoggerOptions.IncludeFormattedMessage = true;
      openTelemetryLoggerOptions.IncludeScopes = true;
    });

    hostApplicationBuilder.Services.AddOpenTelemetry()
        .WithMetrics(meterProviderBuilder =>
        {
          meterProviderBuilder.AddAspNetCoreInstrumentation()
                  .AddHttpClientInstrumentation()
                  .AddRuntimeInstrumentation()
                  .AddMeter(TimeWarp.Foundation.Configuration.JobTelemetry.Name)
                  .AddMeter(TimeWarp.Foundation.Configuration.AnalyticsMeters.MeterName)
                  .AddMeter(TimeWarp.Foundation.Configuration.GenAiTelemetry.MeterName);
        })
        .WithTracing(tracerProviderBuilder =>
        {
          tracerProviderBuilder.AddAspNetCoreInstrumentation()
                  .AddHttpClientInstrumentation()
                  .AddSource(TimeWarp.Foundation.Configuration.JobTelemetry.Name)
                  .AddSource(TimeWarp.Foundation.Configuration.GenAiTelemetry.SourceName);
        });

    hostApplicationBuilder.AddOpenTelemetryExporters();

    return hostApplicationBuilder;
  }

  private static IHostApplicationBuilder AddOpenTelemetryExporters(this IHostApplicationBuilder hostApplicationBuilder)
  {
    if (!hostApplicationBuilder.TryAddSecondaryOtlpExporters())
    {
      bool useOtlpExporter = !string.IsNullOrWhiteSpace(hostApplicationBuilder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

      if (useOtlpExporter)
      {
        hostApplicationBuilder.Services.AddOpenTelemetry().UseOtlpExporter();
      }
    }

    return hostApplicationBuilder;
  }

  public static IHostApplicationBuilder AddDefaultHealthChecks(this IHostApplicationBuilder hostApplicationBuilder)
  {
    ArgumentNullException.ThrowIfNull(hostApplicationBuilder);

    hostApplicationBuilder.Services.AddHealthChecks()
        .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

    return hostApplicationBuilder;
  }

  public static WebApplication MapDefaultEndpoints(this WebApplication webApplication)
  {
    ArgumentNullException.ThrowIfNull(webApplication);

    webApplication.MapHealthChecks(TimeWarp.Foundation.Configuration.HealthEndpointPaths.Alive, new HealthCheckOptions
    {
      Predicate = healthCheckRegistration => healthCheckRegistration.Tags.Contains("live")
    }).AllowAnonymous();

    if (webApplication.Environment.IsDevelopment())
    {
      webApplication.MapHealthChecks(TimeWarp.Foundation.Configuration.HealthEndpointPaths.Health);

    }

    return webApplication;
  }
}
