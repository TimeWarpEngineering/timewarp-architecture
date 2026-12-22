#region Purpose
// Production-safety guard over the Kubernetes publish output: runs the AppHost's
// publish pipeline with Publish:Target=kubernetes and inspects the generated Helm chart.
// One partial class across files: secrets/storage facts in kubernetes-publish-secrets-tests.cs,
// publish and chart parsing in kubernetes-publish-chart-parsing.cs. One class keeps one publish per run.
#endregion

#region Design
// Same two-source shape as compose-publish-tests. By default SetupOnce runs the publish pipeline
// in-proc (step publish-k8s, Production environment) into a temp directory — no images, no cluster,
// no AppHost run. When TIMEWARP_HELM_OUTPUT names a directory, the facts inspect THAT chart instead:
// `dev publish kubernetes` runs the real `aspire publish` CLI and points this suite at its output, so
// CI checks the exact chart it uploads (and helm-lints). The in-proc publish runs only publish-k8s;
// Publish_Should_StayLoadableByHelm is meaningful on the CLI output, where the EF migration steps
// also write into the chart directory.
// The chart is read as Helm sees it before rendering: templates/**.yaml plus values.yaml. Quoted
// template expressions ("{{ .Values.x }}") are plain YAML strings; the few unquoted ones (integer
// ports, `{{ ... | int }}`) are not valid YAML, so they are swapped for a 0 before parsing. A value
// that is exactly "{{ .Values.<path> }}" is resolved against values.yaml, so a check reads the value an
// operator's `helm install` would apply with default values.
// Every rule is conditional on the services the template flags emitted: no ingress (yarp off) means
// NO cluster Ingress and no externally reachable Service; no postgres/web-server means their rules do
// not apply. Browser-log forwarding and the dashboard REPL are gated on the
// hosting environment, so "absent" means no workload is configured as Development/Testing and the
// chart carries no dashboard workload at all.
// State DevTools is run-mode only: no timewarp-devtools resource, no timewarp-dev-tools resource
// (the app's DevTools host, task 595), and no TIMEWARP_STATE_DEVTOOLS_ENDPOINT anywhere in the output. Nor any inspector CORS
// variable (TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS, TimeWarp__State__DevTools__CorsOrigins).
// SigNoz is run-mode only: the in-proc publish passes Observability:SigNoz:Url, and the
// chart still has no signoz workload. Without that argument the absence check would pass even if
// the run-mode gate were removed.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal partial class KubernetesPublish_Given_
{
  internal const string OutputEnvironmentVariable = "TIMEWARP_HELM_OUTPUT";
  private const string IngressComponent = "ingress";
  private const string PostgresComponent = "postgres";
  private const string WebServerComponent = "web-server";
  private const string SigNozUrlArgument = "--Observability:SigNoz:Url=https://observability.example";
  private const string SecondaryOtlpEndpointArgument = "--Observability:SigNoz:OtlpEndpoint=https://otlp.example:4318";
  private const long HelmMaxFileBytes = 5 * 1024 * 1024;

  private static string OutputDirectory = null!;
  private static bool OwnsOutputDirectory;
  private static List<YamlMappingNode> Manifests = null!;
  private static YamlMappingNode ValuesYamlMappingNode = null!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<KubernetesPublish_Given_>();

  public static async Task SetupOnce()
  {
    string? provided = Environment.GetEnvironmentVariable(OutputEnvironmentVariable);
    if (string.IsNullOrWhiteSpace(provided))
    {
      OutputDirectory = Directory.CreateTempSubdirectory("helm-publish-").FullName;
      OwnsOutputDirectory = true;
      await PublishInProcAsync(OutputDirectory);
    }
    else
    {
      OutputDirectory = Path.GetFullPath(provided);
    }

    File.Exists(Path.Combine(OutputDirectory, "Chart.yaml")).ShouldBeTrue($"publish produced no Chart.yaml in {OutputDirectory}");
    ValuesYamlMappingNode = LoadDocuments(Path.Combine(OutputDirectory, "values.yaml")).Single();
    Manifests = [.. Directory.EnumerateFiles(Path.Combine(OutputDirectory, "templates"), "*.yaml", SearchOption.AllDirectories)
      .Order(StringComparer.Ordinal)
      .SelectMany(LoadDocuments)];
    Manifests.ShouldNotBeEmpty();
  }

  public static Task CleanUpOnce()
  {
    if (OwnsOutputDirectory && Directory.Exists(OutputDirectory))
    {
      Directory.Delete(OutputDirectory, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static async Task Publish_Should_OnlyExposeTheIngressOutsideTheCluster()
  {
    foreach (YamlMappingNode serviceYamlMappingNode in OfKind("Service"))
    {
      (Scalar(Mapping(serviceYamlMappingNode, "spec"), "type") ?? "ClusterIP").ShouldBe("ClusterIP", $"Service '{Name(serviceYamlMappingNode)}' is externally reachable");
    }

    foreach (YamlMappingNode workloadYamlMappingNode in Workloads())
    {
      foreach (YamlMappingNode containerYamlMappingNode in Containers(workloadYamlMappingNode))
      {
        foreach (YamlMappingNode portYamlMappingNode in Items(containerYamlMappingNode, "ports"))
        {
          Scalar(portYamlMappingNode, "hostPort").ShouldBeNull($"workload '{Name(workloadYamlMappingNode)}' binds a host port");
        }
      }
    }

    bool hasIngress = Workloads().Any(workloadYamlMappingNode => Component(workloadYamlMappingNode) == IngressComponent);
    List<YamlMappingNode> ingresses = OfKind("Ingress");
    OfKind("HTTPRoute").ShouldBeEmpty();
    if (!hasIngress)
    {
      ingresses.ShouldBeEmpty();
      await Task.CompletedTask;
      return;
    }

    string ingressService = Name(OfKind("Service").Single(serviceYamlMappingNode => Component(serviceYamlMappingNode) == IngressComponent));
    YamlMappingNode ingressYamlMappingNode = ingresses.ShouldHaveSingleItem();
    List<string> backends = [.. BackendServices(ingressYamlMappingNode)];
    backends.ShouldNotBeEmpty();
    backends.ShouldAllBe(backend => backend == ingressService);

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_StayLoadableByHelm()
  {
    foreach (string file in Directory.EnumerateFiles(OutputDirectory, "*", SearchOption.AllDirectories))
    {
      new FileInfo(file).Length.ShouldBeLessThanOrEqualTo(HelmMaxFileBytes, $"{Path.GetRelativePath(OutputDirectory, file)} exceeds Helm's chart file limit");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoDashboard()
  {
    foreach (YamlMappingNode workloadYamlMappingNode in Workloads())
    {
      Name(workloadYamlMappingNode).ShouldNotContain("dashboard");
      foreach (YamlMappingNode containerYamlMappingNode in Containers(workloadYamlMappingNode))
      {
        Scalar(containerYamlMappingNode, "image")?.ShouldNotContain("aspire-dashboard");
      }
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoStateDevTools()
  {
    foreach (YamlMappingNode manifestYamlMappingNode in Manifests)
    {
      Name(manifestYamlMappingNode).ShouldNotContain("timewarp-devtools");
      Name(manifestYamlMappingNode).ShouldNotContain("timewarp-dev-tools");
    }

    foreach ((string owner, string key, string _) in EnvironmentEntries())
    {
      key.ShouldNotBe("TIMEWARP_STATE_DEVTOOLS_ENDPOINT", $"{owner} points at State DevTools");
      key.ShouldNotContain("DEVTOOLS", Case.Insensitive, $"{owner} carries a State DevTools variable");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoSigNoz()
  {
    foreach (YamlMappingNode manifestYamlMappingNode in Manifests)
    {
      Name(manifestYamlMappingNode).ShouldNotContain("signoz");
    }

    foreach ((string owner, string key, string value) in EnvironmentEntries())
    {
      key.ShouldNotContain("SecondaryOtlp", Case.Insensitive, $"{owner} forwards a secondary OTLP setting");
      value.ShouldNotContain("otlp.example", Case.Insensitive, $"{owner} carries the secondary OTLP endpoint");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NeverEnableMockAuth()
  {
    foreach ((string owner, string key, string _) in EnvironmentEntries())
    {
      key.ShouldNotContain("UseMock", Case.Insensitive, $"{owner} carries a mock-auth setting");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NotRunAnyWorkloadAsDevelopmentOrTesting()
  {
    foreach ((string owner, string key, string value) in EnvironmentEntries())
    {
      if (key is "ASPNETCORE_ENVIRONMENT" or "DOTNET_ENVIRONMENT")
      {
        new[] { "Development", "Testing" }.ShouldNotContain(
          environment => string.Equals(environment, value, StringComparison.OrdinalIgnoreCase), $"{owner}:{key}={value}");
      }
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NotLogBelowInformation()
  {
    foreach ((string owner, string key, string value) in EnvironmentEntries().Where(entry => entry.Key.StartsWith("Logging__LogLevel__", StringComparison.OrdinalIgnoreCase)))
    {
      new[] { "Debug", "Trace" }.ShouldNotContain(
        level => string.Equals(level, value, StringComparison.OrdinalIgnoreCase), $"{owner}:{key}={value}");
    }

    await Task.CompletedTask;
  }
}
