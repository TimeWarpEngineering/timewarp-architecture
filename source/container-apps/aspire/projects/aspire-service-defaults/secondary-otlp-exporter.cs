#region Purpose
// Registers a second OTLP exporter when Observability:SecondaryOtlp:Endpoint is set, beside the Aspire dashboard exporter.
#endregion

#region Design
// OpenTelemetry.Exporter.OpenTelemetryProtocol 1.21 throws NotSupportedException from
// AddOtlpExporter when UseOtlpExporter has already registered the cross-cutting exporter. While a
// secondary endpoint is configured this type registers the primary exporter (when
// OTEL_EXPORTER_OTLP_ENDPOINT is set) and one named exporter per signal (secondary-traces,
// secondary-metrics, secondary-logs). The caller skips UseOtlpExporter. An unset, blank, or
// non-http(s) endpoint registers nothing and returns false so the caller keeps UseOtlpExporter.
// Each name has its own OtlpExporterOptions. Setting Endpoint clears AppendSignalPathToEndpoint,
// which is not a public setter. An http/protobuf exporter is therefore given the full signal URL
// (base plus v1/traces, v1/metrics, or v1/logs). gRPC is given the base URI; its export client
// appends the service path either way. Headers are optional. When they are unset the callback sets
// Headers to empty so the dashboard API key Aspire puts in OTEL_EXPORTER_OTLP_HEADERS is not sent
// to the second collector. Header values are not logged. Protocol is grpc or http/protobuf; any
// other text leaves the protocol the process environment already selected. Export failures,
// including an unreachable collector, stay inside the batch exporter and do not fail host startup
// or request handling.
// TryAddSecondaryOtlpExporters: Registers one named secondary OTLP exporter per signal when
// Observability:SecondaryOtlp:Endpoint is an absolute http or https URL. when the secondary
// exporter is registered. The caller must not also call UseOtlpExporter; OpenTelemetry 1.21 throws
// when both are registered.
// ConfigureSecondary: The Endpoint setter clears signal-path appending. Http gets the full signal
// URL. gRPC gets the base URI and appends its service path itself.
// ConfigureSecondary: Empty when unset so the dashboard API key inherited from the process
// environment is not sent.
#endregion

namespace Microsoft.Extensions.Hosting;

public static class SecondaryOtlpExporterExtensions
{
  private const string EndpointKey = "Observability:SecondaryOtlp:Endpoint";
  private const string HeadersKey = "Observability:SecondaryOtlp:Headers";
  private const string ProtocolKey = "Observability:SecondaryOtlp:Protocol";
  private const string PrimaryEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";
  private const string TracesExporterName = "secondary-traces";
  private const string MetricsExporterName = "secondary-metrics";
  private const string LogsExporterName = "secondary-logs";
  private const string TracesSignalPath = "v1/traces";
  private const string MetricsSignalPath = "v1/metrics";
  private const string LogsSignalPath = "v1/logs";

  public static bool TryAddSecondaryOtlpExporters(this IHostApplicationBuilder hostApplicationBuilder)
  {
    ArgumentNullException.ThrowIfNull(hostApplicationBuilder);

    string? configured = hostApplicationBuilder.Configuration[EndpointKey];
    if (string.IsNullOrWhiteSpace(configured) || !IsAbsoluteHttp(configured.Trim()))
    {
      return false;
    }

    Uri endpointUri = new(configured.Trim());
    string? headers = BlankToNull(hostApplicationBuilder.Configuration[HeadersKey]);
    OtlpExportProtocol? otlpExportProtocol = TryParseProtocol(hostApplicationBuilder.Configuration[ProtocolKey]);
    bool exportPrimary = !string.IsNullOrWhiteSpace(hostApplicationBuilder.Configuration[PrimaryEndpointKey]);

    void ConfigureSecondary(OtlpExporterOptions otlpExporterOptions, string signalPath)
    {
      if (otlpExportProtocol is not null)
      {
        otlpExporterOptions.Protocol = otlpExportProtocol.Value;
      }

      otlpExporterOptions.Endpoint = otlpExporterOptions.Protocol == OtlpExportProtocol.HttpProtobuf
        ? WithSignalPath(endpointUri, signalPath)
        : endpointUri;

      otlpExporterOptions.Headers = headers ?? "";
    }

    hostApplicationBuilder.Services.AddOpenTelemetry()
      .WithTracing(tracerProviderBuilder =>
      {
        if (exportPrimary)
        {
          tracerProviderBuilder.AddOtlpExporter();
        }

        tracerProviderBuilder.AddOtlpExporter(TracesExporterName, otlpExporterOptions => ConfigureSecondary(otlpExporterOptions, TracesSignalPath));
      })
      .WithMetrics(meterProviderBuilder =>
      {
        if (exportPrimary)
        {
          meterProviderBuilder.AddOtlpExporter();
        }

        meterProviderBuilder.AddOtlpExporter(MetricsExporterName, otlpExporterOptions => ConfigureSecondary(otlpExporterOptions, MetricsSignalPath));
      });

    hostApplicationBuilder.Services.ConfigureOpenTelemetryLoggerProvider(loggerProviderBuilder =>
    {
      if (exportPrimary)
      {
        loggerProviderBuilder.AddOtlpExporter();
      }

      loggerProviderBuilder.AddOtlpExporter(LogsExporterName, otlpExporterOptions => ConfigureSecondary(otlpExporterOptions, LogsSignalPath));
    });

    return true;
  }

  private static Uri WithSignalPath(Uri endpointUri, string signalPath)
  {
    string absolute = endpointUri.AbsoluteUri;
    if (absolute.EndsWith(signalPath, StringComparison.OrdinalIgnoreCase))
    {
      return endpointUri;
    }

    string separator = absolute.Length > 0 && absolute[^1] == '/' ? "" : "/";
    return new Uri(absolute + separator + signalPath);
  }

  private static bool IsAbsoluteHttp(string candidate) =>
    Uri.TryCreate(candidate, UriKind.Absolute, out Uri? uri)
      && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
      && !string.IsNullOrEmpty(uri.Host);

  private static OtlpExportProtocol? TryParseProtocol(string? value)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      return null;
    }

    string candidate = value.Trim();
    if (candidate.Equals("grpc", StringComparison.OrdinalIgnoreCase))
    {
      return OtlpExportProtocol.Grpc;
    }

    if (candidate.Equals("http/protobuf", StringComparison.OrdinalIgnoreCase))
    {
      return OtlpExportProtocol.HttpProtobuf;
    }

    return null;
  }

  private static string? BlankToNull(string? value) =>
    string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
