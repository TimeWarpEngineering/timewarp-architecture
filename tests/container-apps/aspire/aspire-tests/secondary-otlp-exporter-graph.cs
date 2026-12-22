#region Purpose
// Reads the live OpenTelemetry exporter graph for the secondary OTLP ServiceDefaults tests.
#endregion

#region Design
// OtlpTraceExporter and OtlpMetricExporter keep one transmission handler. OtlpLogExporter defers
// its client behind LazyExportClient until the first export. The handler's parent provider also
// reaches the other signals, so the reader uses the handler field instead of a second graph walk.
// Endpoint and Headers live on OtlpExportClient. The header map always includes User-Agent.
#endregion

namespace Aspire.Tests;

internal static class SecondaryOtlpExporterGraph
{
  internal static SignalSnapshots Read(IHost host)
  {
    ArgumentNullException.ThrowIfNull(host);

    TracerProvider tracesTracerProvider = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
      .GetRequiredService<TracerProvider>(host.Services);
    MeterProvider metricsMeterProvider = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
      .GetRequiredService<MeterProvider>(host.Services);
    object logs = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
      .GetServices<ILoggerProvider>(host.Services)
      .Single(loggerProvider => loggerProvider.GetType().Name == "OpenTelemetryLoggerProvider");
    return new SignalSnapshots(
      ReadExporters(tracesTracerProvider, "OtlpTraceExporter"),
      ReadExporters(metricsMeterProvider, "OtlpMetricExporter"),
      ReadExporters(logs, "OtlpLogExporter"));
  }

  private static List<ExporterSnapshot> ReadExporters(object root, string exporterTypeName)
  {
    List<ExporterSnapshot> snapshots = [];
    foreach (object exporter in Find(root, exporterTypeName))
    {
      object? handler = ReadMember(exporter, "transmissionHandler");
      if (handler is null)
      {
        throw new InvalidOperationException($"{exporterTypeName} did not carry a transmission handler.");
      }

      object? exportClient = ReadMember(handler, "ExportClient");
      if (exportClient is null)
      {
        throw new InvalidOperationException($"{exporterTypeName} did not carry an export client.");
      }

      object client = ResolveExportClient(exportClient);
      bool http = client.GetType().Name == "OtlpHttpExportClient";
      Uri? endpointUri = ReadMember(client, "Endpoint") as Uri;
      string path = endpointUri?.AbsolutePath ?? "";
      path.ShouldContain(SignalPathFragment(exporterTypeName, http));
      snapshots.Add(new ExporterSnapshot(
        endpointUri,
        http ? "HttpProtobuf" : "Grpc",
        FormatHeaders(ReadMember(client, "Headers"))));
    }

    return snapshots;
  }

  private static object ResolveExportClient(object exportClient)
  {
    if (exportClient.GetType().Name != "LazyExportClient")
    {
      return exportClient;
    }

    object? lazy = ReadMember(exportClient, "exportClient");
    if (lazy is null)
    {
      throw new InvalidOperationException("LazyExportClient did not carry its factory.");
    }

    PropertyInfo? valuePropertyInfo = lazy.GetType().GetProperty("Value");
    object? created = valuePropertyInfo?.GetValue(lazy);
    if (created is null)
    {
      throw new InvalidOperationException("LazyExportClient did not create an export client.");
    }

    return created;
  }

  private static string SignalPathFragment(string exporterTypeName, bool http) =>
    (exporterTypeName, http) switch
    {
      ("OtlpTraceExporter", true) => "v1/traces",
      ("OtlpMetricExporter", true) => "v1/metrics",
      ("OtlpLogExporter", true) => "v1/logs",
      ("OtlpTraceExporter", false) => "TraceService/Export",
      ("OtlpMetricExporter", false) => "MetricsService/Export",
      ("OtlpLogExporter", false) => "LogsService/Export",
      _ => throw new InvalidOperationException($"No OTLP signal path is known for {exporterTypeName}."),
    };

  private static object? ReadMember(object target, string name)
  {
    for (Type? currentType = target.GetType(); currentType is not null && currentType != typeof(object); currentType = currentType.BaseType)
    {
      PropertyInfo? propertyInfo = currentType.GetProperty(
        name,
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
      if (propertyInfo is not null)
      {
        return propertyInfo.GetValue(target);
      }

      FieldInfo? fieldInfo = currentType.GetField(
        name,
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
      if (fieldInfo is not null)
      {
        return fieldInfo.GetValue(target);
      }
    }

    return null;
  }

  private static string FormatHeaders(object? headers)
  {
    if (headers is not System.Collections.IEnumerable enumerable || headers is string)
    {
      return headers?.ToString() ?? "";
    }

    List<string> pairs = [];
    foreach (object? item in enumerable)
    {
      if (item is System.Collections.DictionaryEntry dictionaryEntry)
      {
        pairs.Add($"{dictionaryEntry.Key}={dictionaryEntry.Value}");
        continue;
      }

      if (item is null)
      {
        continue;
      }

      Type itemType = item.GetType();
      PropertyInfo? keyPropertyInfo = itemType.GetProperty("Key");
      PropertyInfo? valuePropertyInfo = itemType.GetProperty("Value");
      if (keyPropertyInfo is not null && valuePropertyInfo is not null)
      {
        pairs.Add($"{keyPropertyInfo.GetValue(item)}={valuePropertyInfo.GetValue(item)}");
      }
    }

    return string.Join(',', pairs);
  }

  private static List<object> Find(object root, string typeName)
  {
    List<object> found = [];
    HashSet<object> seen = new(ReferenceEqualityComparer.Instance);
    Walk(root, 0, seen, found, typeName);
    return found;
  }

  private static void Walk(object? value, int depth, HashSet<object> seen, List<object> found, string typeName)
  {
    if (value is null || depth > 16 || value is string or Uri or Delegate)
    {
      return;
    }

    Type type = value.GetType();
    if (type.IsPrimitive || type.IsEnum)
    {
      return;
    }

    if (!type.IsValueType && !seen.Add(value))
    {
      return;
    }

    if (type.Name == typeName)
    {
      found.Add(value);
    }

    if (value is System.Collections.IEnumerable enumerable)
    {
      try
      {
        foreach (object? item in enumerable)
        {
          Walk(item, depth + 1, seen, found, typeName);
        }
      }
      catch (InvalidOperationException)
      {
        return;
      }
    }

    for (Type? currentType = type; currentType is not null && currentType != typeof(object); currentType = currentType.BaseType)
    {
      foreach (FieldInfo fieldInfo in currentType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
      {
        if (fieldInfo.FieldType.IsPointer || fieldInfo.FieldType == typeof(IntPtr) || fieldInfo.FieldType == typeof(UIntPtr))
        {
          continue;
        }

        object? fieldValue;
        try
        {
          fieldValue = fieldInfo.GetValue(value);
        }
        catch (FieldAccessException)
        {
          continue;
        }
        catch (NotSupportedException)
        {
          continue;
        }
        catch (TargetException)
        {
          continue;
        }

        Walk(fieldValue, depth + 1, seen, found, typeName);
      }
    }
  }

  internal sealed record SignalSnapshots(
    List<ExporterSnapshot> Traces,
    List<ExporterSnapshot> Metrics,
    List<ExporterSnapshot> Logs);

  internal sealed record ExporterSnapshot(Uri? EndpointUri, string Protocol, string Headers);
}
