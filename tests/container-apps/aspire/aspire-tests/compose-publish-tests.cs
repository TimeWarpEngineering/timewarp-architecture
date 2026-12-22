#region Purpose
// Production-safety guard over the Docker Compose publish output: runs the AppHost's
// publish pipeline and inspects the generated docker-compose.yaml and .env.
#endregion

#region Design
// Two sources, one rule set. By default SetupOnce runs the publish pipeline in-proc
// (DistributedApplicationTestingBuilder with the publish operation, step publish-compose) into a temp
// directory — no containers, no images, no AppHost run. It pins the Production environment, as the
// `aspire publish` CLI does by default (the testing builder would otherwise publish as Development). When TIMEWARP_COMPOSE_OUTPUT names a
// directory, the facts inspect THAT output instead: `dev publish compose` runs the real
// `aspire publish` CLI and points this suite at its artifact, so CI checks the exact files it uploads.
// Only the publish-compose step runs in-proc: the EF migration script/bundle steps need dotnet-ef and
// add nothing to compose.yaml (the CLI path still produces them).
// Every rule is conditional on the services the template flags emitted: no ingress (yarp off) means
// NO service may publish a host port; no postgres/web-server means their rules do not apply. The
// parsed compose model is plain YamlDotNet (a transitive Aspire.Hosting dependency), not Aspire's
// internal ComposeFile types, so the guard reads what an operator's `docker compose` reads.
// Browser-log forwarding and the dashboard REPL are gated on the hosting
// environment, so "absent" here means no service is configured as Development/Testing and no
// dashboard service exists at all. RunMode_Should_CarryNoPublishOnlyWiring is the other half of
// "publish-only": the run-mode model gains no publish parameters and keeps web-server external.
// PublishedIngressPort_Should_DefaultToTheCommittedParameter checks the publish model, not
// the files: `aspire publish` leaves every .env value blank, and the ingress-port default the deploy
// step writes there must be the committed Parameters:ingress-port.
// State DevTools is run-mode only: no timewarp-devtools resource, no timewarp-dev-tools resource
// (the app's DevTools host, task 595), and no TIMEWARP_STATE_DEVTOOLS_ENDPOINT anywhere in the output. Nor any inspector CORS
// variable (TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS, TimeWarp__State__DevTools__CorsOrigins).
// SigNoz is run-mode only: the in-proc publish passes Observability:SigNoz:Url, and the
// compose file still has no signoz service. Without that argument the absence check would pass
// even if the run-mode gate were removed.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal partial class ComposePublish_Given_
{
  internal const string OutputEnvironmentVariable = "TIMEWARP_COMPOSE_OUTPUT";
  private const string IngressService = "ingress";
  private const string PostgresService = "postgres";
  private const string WebServerService = "web-server";
  private const string StateDevToolsResource = "timewarp-devtools";
  private const string DevToolsHostResource = "timewarp-dev-tools";
  private const string StateDevToolsEndpointVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";
  private const string SigNozUrlArgument = "--Observability:SigNoz:Url=https://observability.example";
  private const string SecondaryOtlpEndpointArgument = "--Observability:SigNoz:OtlpEndpoint=https://otlp.example:4318";

  private static string OutputDirectory = null!;
  private static bool OwnsOutputDirectory;
  private static YamlMappingNode ServicesYamlMappingNode = null!;
  private static YamlMappingNode? VolumesYamlMappingNode;
  private static Dictionary<string, string> EnvFile = null!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ComposePublish_Given_>();

  public static async Task SetupOnce()
  {
    string? provided = Environment.GetEnvironmentVariable(OutputEnvironmentVariable);
    if (string.IsNullOrWhiteSpace(provided))
    {
      OutputDirectory = Directory.CreateTempSubdirectory("compose-publish-").FullName;
      OwnsOutputDirectory = true;
      await PublishInProcAsync(OutputDirectory);
    }
    else
    {
      OutputDirectory = Path.GetFullPath(provided);
    }

    string composePath = Path.Combine(OutputDirectory, "docker-compose.yaml");
    File.Exists(composePath).ShouldBeTrue($"publish produced no {composePath}");

    var yamlStream = new YamlStream();
    using (var streamReader = new StreamReader(composePath))
    {
      yamlStream.Load(streamReader);
    }

    var rootYamlMappingNode = (YamlMappingNode)yamlStream.Documents.Single().RootNode;
    ServicesYamlMappingNode = (YamlMappingNode)rootYamlMappingNode.Children[new YamlScalarNode("services")];
    VolumesYamlMappingNode = rootYamlMappingNode.Children.TryGetValue(new YamlScalarNode("volumes"), out YamlNode? volumesYamlNode) ? (YamlMappingNode)volumesYamlNode : null;
    EnvFile = ReadEnvFile(Path.Combine(OutputDirectory, ".env"));
  }

  public static Task CleanUpOnce()
  {
    if (OwnsOutputDirectory && Directory.Exists(OutputDirectory))
    {
      Directory.Delete(OutputDirectory, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static async Task Publish_Should_OnlyExposeIngressToTheHost()
  {
    bool hasIngress = ServiceNames().Contains(IngressService);
    foreach (string service in ServiceNames())
    {
      List<string> ports = Sequence(Service(service), "ports");
      if (hasIngress && service == IngressService)
      {
        ports.ShouldHaveSingleItem().ShouldStartWith("${INGRESS_PORT}:");
        EnvFile.ShouldContainKey("INGRESS_PORT");
      }
      else
      {
        ports.ShouldBeEmpty($"service '{service}' publishes a host port; only the ingress may");
      }
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoDashboard()
  {
    foreach (string service in ServiceNames())
    {
      service.ShouldNotContain("dashboard");
      Scalar(Service(service), "image")?.ShouldNotContain("aspire-dashboard");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoStateDevTools()
  {
    foreach (string service in ServiceNames())
    {
      service.ShouldNotContain(StateDevToolsResource);
      service.ShouldNotContain(DevToolsHostResource);
      Scalar(Service(service), "image")?.ShouldNotContain("dev-tools-host");
      ServiceEnvironment(service).Keys.ShouldNotContain(StateDevToolsEndpointVariable, $"service '{service}' points at State DevTools");
      ServiceEnvironment(service).Keys.ShouldNotContain(key => key.Contains("DEVTOOLS", StringComparison.OrdinalIgnoreCase),
        $"service '{service}' carries a State DevTools variable");
    }

    EnvFile.Keys.ShouldNotContain(key => key.Contains("DEVTOOLS", StringComparison.OrdinalIgnoreCase));

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoSigNoz()
  {
    foreach (string service in ServiceNames())
    {
      service.ShouldNotContain("signoz");
      ServiceEnvironment(service).Keys.ShouldNotContain(
        key => key.Contains("SecondaryOtlp", StringComparison.Ordinal),
        $"service '{service}' forwards a secondary OTLP setting");
    }

    string composeText = File.ReadAllText(Path.Combine(OutputDirectory, "docker-compose.yaml"));
    composeText.ShouldNotContain("SecondaryOtlp");
    composeText.ShouldNotContain("otlp.example");
    EnvFile.Keys.ShouldNotContain(key => key.Contains("SecondaryOtlp", StringComparison.Ordinal));

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NeverEnableMockAuth()
  {
    foreach (string service in ServiceNames())
    {
      ServiceEnvironment(service).Keys.ShouldNotContain(
        key => key.Contains("UseMock", StringComparison.OrdinalIgnoreCase),
        $"service '{service}' carries a mock-auth setting");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NotRunAnyServiceAsDevelopmentOrTesting()
  {
    foreach (string service in ServiceNames())
    {
      Dictionary<string, string> environment = ServiceEnvironment(service);
      foreach (string key in new[] { "ASPNETCORE_ENVIRONMENT", "DOTNET_ENVIRONMENT" })
      {
        if (environment.TryGetValue(key, out string? value))
        {
          new[] { "Development", "Testing" }.ShouldNotContain(
            environment => string.Equals(environment, value, StringComparison.OrdinalIgnoreCase), $"{service}:{key}={value}");
        }
      }
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NotLogBelowInformation()
  {
    foreach (string service in ServiceNames())
    {
      foreach ((string key, string value) in ServiceEnvironment(service).Where(keyValuePair => keyValuePair.Key.StartsWith("Logging__LogLevel__", StringComparison.OrdinalIgnoreCase)))
      {
        new[] { "Debug", "Trace" }.ShouldNotContain(
          level => string.Equals(level, value, StringComparison.OrdinalIgnoreCase), $"{service}:{key}={value}");
      }
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_KeepSecretsAsEnvParameters()
  {
    foreach (string service in ServiceNames())
    {
      foreach ((string key, string value) in ServiceEnvironment(service))
      {
        if (key.Contains("PASSWORD", StringComparison.OrdinalIgnoreCase) || key.Contains("SECRET", StringComparison.OrdinalIgnoreCase))
        {
          value.ShouldMatch(@"^\$\{[A-Z0-9_]+\}$", $"{service}:{key} is a literal, not an .env parameter");
        }

        if (value.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
          value.ShouldContain("Password=${", Case.Insensitive, $"{service}:{key} embeds a literal password");
        }

        foreach (Match credentialMatch in UriCredential().Matches(value))
        {
          credentialMatch.Groups[1].Value.ShouldMatch(@"^\$\{[A-Z0-9_]+\}$", $"{service}:{key} embeds a literal URI password");
        }
      }
    }

    if (ServiceNames().Contains(PostgresService))
    {
      ServiceEnvironment(PostgresService)["POSTGRES_PASSWORD"].ShouldBe("${POSTGRES_PASSWORD}");
      EnvFile.ShouldContainKey("POSTGRES_PASSWORD");
    }

    if (ServiceNames().Contains(WebServerService))
    {
      ServiceEnvironment(WebServerService)["Authentication__Entra__ClientSecret"].ShouldBe("${ENTRA_CLIENT_SECRET}");
      EnvFile.ShouldContainKey("ENTRA_CLIENT_SECRET");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_PersistPostgresInANamedVolume()
  {
    if (!ServiceNames().Contains(PostgresService))
    {
      return;
    }

    YamlMappingNode volumeYamlMappingNode = ((YamlSequenceNode)Service(PostgresService).Children[new YamlScalarNode("volumes")])
      .Children.Cast<YamlMappingNode>().ShouldHaveSingleItem();
    Scalar(volumeYamlMappingNode, "type").ShouldBe("volume");
    Scalar(volumeYamlMappingNode, "target").ShouldBe("/var/lib/postgresql");
    Scalar(volumeYamlMappingNode, "source").ShouldBe("postgres-data");
    VolumesYamlMappingNode.ShouldNotBeNull().Children.Keys.Select(keyYamlNode => ((YamlScalarNode)keyYamlNode).Value).ShouldContain("postgres-data");
    ServiceEnvironment(PostgresService)["POSTGRES_DB"].ShouldBe("postgres-db");

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_WireMicrosoft365FromTheClientIdParameter()
  {
    if (!ServiceNames().Contains(WebServerService))
    {
      return;
    }

    Dictionary<string, string> environment = ServiceEnvironment(WebServerService);
    environment["Authentication__Entra__ClientId"].ShouldBe("${ENTRA_CLIENT_ID}");
    environment.Keys.ShouldNotContain(key => key.StartsWith("SignInOptions__", StringComparison.Ordinal));
    EnvFile.ShouldContainKey("ENTRA_CLIENT_ID");
    EnvFile.ShouldNotContainKey("ENTRA_ENABLED");
    await Task.CompletedTask;
  }

  public static async Task RunMode_Should_CarryNoPublishOnlyWiring()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    string[] publishOnlyParameters =
      ["ingress-port", "entra-tenant-id", "entra-client-id", "entra-client-secret", "entra-public-origin"];
    appHostDistributedApplicationTestingBuilder.Resources.OfType<ParameterResource>().Select(parameterResource => parameterResource.Name)
      .ShouldNotContain(name => publishOnlyParameters.Contains(name));

    IResource? webServerResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == WebServerService);
    if (webServerResource is not null)
    {
      webServerResource.Annotations.OfType<EndpointAnnotation>().Where(endpointAnnotation => endpointAnnotation.UriScheme.StartsWith("http", StringComparison.Ordinal))
        .ShouldAllBe(endpointAnnotation => endpointAnnotation.IsExternal);
    }
  }

  public static async Task PublishedIngressPort_Should_DefaultToTheCommittedParameter()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--operation", "publish", "--step", "publish-compose"],
        (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");

    ParameterResource? ingressPortParameterResource = appHostDistributedApplicationTestingBuilder.Resources.OfType<ParameterResource>().SingleOrDefault(parameterResource => parameterResource.Name == "ingress-port");
    if (ingressPortParameterResource is null)
    {
      ServiceNames().ShouldNotContain(IngressService);
      return;
    }

    string committed = appHostDistributedApplicationTestingBuilder.Configuration["Parameters:ingress-port"].ShouldNotBeNull();
    int.TryParse(committed, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int port).ShouldBeTrue(committed);
    port.ShouldBeInRange(1, 65535);
    ingressPortParameterResource.Default.ShouldNotBeNull().GetDefaultValue().ShouldBe(committed);
  }

  private static async Task PublishInProcAsync(string outputDirectory)
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--operation", "publish", "--step", "publish-compose", "--output-path", outputDirectory, SigNozUrlArgument, SecondaryOtlpEndpointArgument],
        (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");

    await using DistributedApplication distributedApplication = await appHostDistributedApplicationTestingBuilder.BuildAsync();
    await distributedApplication.RunAsync();
  }

  private static Dictionary<string, string> ReadEnvFile(string path)
  {
    File.Exists(path).ShouldBeTrue($"publish produced no {path}");
    return File.ReadAllLines(path)
      .Where(line => line.Length > 0 && !line.StartsWith('#', StringComparison.Ordinal))
      .Select(line => line.Split('=', 2))
      .ToDictionary(parts => parts[0], parts => parts.Length > 1 ? parts[1] : "");
  }

  private static List<string> ServiceNames() =>
    [.. ServicesYamlMappingNode.Children.Keys.Select(keyYamlNode => ((YamlScalarNode)keyYamlNode).Value!)];

  private static YamlMappingNode Service(string name) =>
    (YamlMappingNode)ServicesYamlMappingNode.Children[new YamlScalarNode(name)];

  private static Dictionary<string, string> ServiceEnvironment(string service) =>
    Service(service).Children.TryGetValue(new YamlScalarNode("environment"), out YamlNode? yamlNode)
      ? ((YamlMappingNode)yamlNode).Children.ToDictionary(keyValuePair => ((YamlScalarNode)keyValuePair.Key).Value!, keyValuePair => ((YamlScalarNode)keyValuePair.Value).Value ?? "")
      : [];

  private static List<string> Sequence(YamlMappingNode yamlMappingNode, string key) =>
    yamlMappingNode.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? valueYamlNode)
      ? [.. ((YamlSequenceNode)valueYamlNode).Children.Select(yamlNode => ((YamlScalarNode)yamlNode).Value ?? "")]
      : [];

  [GeneratedRegex(@"://[^/:@\s]+:([^@\s]+)@")]
  private static partial Regex UriCredential();

  private static string? Scalar(YamlMappingNode yamlMappingNode, string key) =>
    yamlMappingNode.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? valueYamlNode) ? ((YamlScalarNode)valueYamlNode).Value : null;
}
