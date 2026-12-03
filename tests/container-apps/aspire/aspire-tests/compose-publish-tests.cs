#region Purpose
// Production-safety guard over the Docker Compose publish output (task 070-003): runs the AppHost's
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
// Browser-log forwarding (task 261) and the dashboard REPL (task 262) are gated on the hosting
// environment, so "absent" here means no service is configured as Development/Testing and no
// dashboard service exists at all. RunMode_Should_CarryNoPublishOnlyWiring is the other half of
// "publish-only": the run-mode model gains no publish parameters and keeps web-server external.
// PublishedIngressPort_Should_DefaultToTheCommittedParameter (task 311) checks the publish model, not
// the files: `aspire publish` leaves every .env value blank, and the ingress-port default the deploy
// step writes there must be the committed Parameters:ingress-port.
// State DevTools (task 335-001) is run-mode only: no timewarp-devtools resource and no
// TIMEWARP_STATE_DEVTOOLS_ENDPOINT anywhere in the output. Task 335-002: nor any inspector CORS
// variable (TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS, TimeWarp__State__DevTools__CorsOrigins).
// SigNoz (task 417) is run-mode only: the in-proc publish passes Observability:SigNoz:Url, and the
// compose file still has no signoz service. Without that argument the absence check would pass
// even if the run-mode gate were removed.
#endregion

namespace Aspire.Tests;

using YamlDotNet.RepresentationModel;

[TestTag("Integration")]
internal partial class ComposePublish_Given_
{
  internal const string OutputEnvironmentVariable = "TIMEWARP_COMPOSE_OUTPUT";
  private const string IngressService = "ingress";
  private const string PostgresService = "postgres";
  private const string WebServerService = "web-server";
  // Literals, not TimeWarp.State.DevTools.Hosting constants: that package is absent with web off.
  private const string StateDevToolsResource = "timewarp-devtools";
  private const string StateDevToolsEndpointVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";
  private const string SigNozUrlArgument = "--Observability:SigNoz:Url=https://observability.example";
  private const string SecondaryOtlpEndpointArgument = "--Observability:SigNoz:OtlpEndpoint=https://otlp.example:4318";

  private static string OutputDirectory = null!;
  private static bool OwnsOutputDirectory;
  private static YamlMappingNode Services = null!;
  private static YamlMappingNode? Volumes;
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

    var yaml = new YamlStream();
    using (var reader = new StreamReader(composePath))
    {
      yaml.Load(reader);
    }

    var root = (YamlMappingNode)yaml.Documents.Single().RootNode;
    Services = (YamlMappingNode)root.Children[new YamlScalarNode("services")];
    Volumes = root.Children.TryGetValue(new YamlScalarNode("volumes"), out YamlNode? volumes) ? (YamlMappingNode)volumes : null;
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
        // The single host mapping is the ingress-port .env parameter, never a random host port.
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
    // Task 335-001: the TimeWarp.State DevTools inspector is a run-mode-only resource.
    foreach (string service in ServiceNames())
    {
      service.ShouldNotContain(StateDevToolsResource);
      ServiceEnvironment(service).Keys.ShouldNotContain(StateDevToolsEndpointVariable, $"service '{service}' points at State DevTools");
      // Task 335-002: no inspector CORS variable either (run-mode ingress origins).
      ServiceEnvironment(service).Keys.ShouldNotContain(key => key.Contains("DEVTOOLS", StringComparison.OrdinalIgnoreCase),
        $"service '{service}' carries a State DevTools variable");
    }

    EnvFile.Keys.ShouldNotContain(key => key.Contains("DEVTOOLS", StringComparison.OrdinalIgnoreCase));

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoSigNoz()
  {
    // Task 417: PublishInProcAsync sets Observability:SigNoz:Url. The link stays out of the file.
    // Task 536-001: the same publish is given Observability:SigNoz:OtlpEndpoint. Run-mode forwarding
    // must not emit it.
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
    // Browser-log forwarding and the Postgres REPL are Development(/Testing)-only; a published
    // service running as either environment would switch them back on.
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
    // Task 358: a published service never logs at Debug/Trace (EF Core SQL per query fills disks).
    foreach (string service in ServiceNames())
    {
      foreach ((string key, string value) in ServiceEnvironment(service).Where(entry => entry.Key.StartsWith("Logging__LogLevel__", StringComparison.OrdinalIgnoreCase)))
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

        // URI-shaped credentials (scheme://user:password@host) must carry a placeholder password.
        foreach (Match credential in UriCredential().Matches(value))
        {
          credential.Groups[1].Value.ShouldMatch(@"^\$\{[A-Z0-9_]+\}$", $"{service}:{key} embeds a literal URI password");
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

    YamlMappingNode volume = ((YamlSequenceNode)Service(PostgresService).Children[new YamlScalarNode("volumes")])
      .Children.Cast<YamlMappingNode>().ShouldHaveSingleItem();
    Scalar(volume, "type").ShouldBe("volume");
    Scalar(volume, "target").ShouldBe("/var/lib/postgresql");
    Scalar(volume, "source").ShouldBe("postgres-data");
    Volumes.ShouldNotBeNull().Children.Keys.Select(key => ((YamlScalarNode)key).Value).ShouldContain("postgres-data");
    ServiceEnvironment(PostgresService)["POSTGRES_DB"].ShouldBe("postgres-db");

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_AppendMicrosoft365FromAParameter()
  {
    if (!ServiceNames().Contains(WebServerService))
    {
      return;
    }

    Dictionary<string, string> environment = ServiceEnvironment(WebServerService);
    environment["SignInOptions__IncludeMicrosoft365"].ShouldBe("${ENTRA_ENABLED}");
    environment.ShouldNotContainKey("SignInOptions__Methods__0");
    environment.ShouldNotContainKey("SignInOptions__Methods__1");
    EnvFile.ShouldContainKey("ENTRA_ENABLED");
    await Task.CompletedTask;
  }

  public static async Task RunMode_Should_CarryNoPublishOnlyWiring()
  {
    // Publish-only: the dev loop's model keeps its external web-server endpoint and gains none of
    // the publish parameters (which `dev run` would otherwise prompt for).
    await using IDistributedApplicationTestingBuilder appHost =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    string[] publishOnlyParameters =
      ["ingress-port", "entra-enabled", "entra-tenant-id", "entra-client-id", "entra-client-secret", "entra-public-origin"];
    appHost.Resources.OfType<ParameterResource>().Select(parameter => parameter.Name)
      .ShouldNotContain(name => publishOnlyParameters.Contains(name));

    IResource? webServer = appHost.Resources.SingleOrDefault(resource => resource.Name == WebServerService);
    if (webServer is not null)
    {
      webServer.Annotations.OfType<EndpointAnnotation>().Where(endpoint => endpoint.UriScheme.StartsWith("http", StringComparison.Ordinal))
        .ShouldAllBe(endpoint => endpoint.IsExternal);
    }
  }

  public static async Task PublishedIngressPort_Should_DefaultToTheCommittedParameter()
  {
    // Task 311: ingress-port has no literal in the AppHost. Its publish default (what `aspire deploy` /
    // prepare-compose write into the .env) is the committed Parameters:ingress-port.
    await using IDistributedApplicationTestingBuilder appHost =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--operation", "publish", "--step", "publish-compose"],
        (_, settings) => settings.EnvironmentName = "Production");

    ParameterResource? ingressPort = appHost.Resources.OfType<ParameterResource>().SingleOrDefault(parameter => parameter.Name == "ingress-port");
    if (ingressPort is null)
    {
      // yarp off: no ingress, so no host port and no ingress-port parameter.
      ServiceNames().ShouldNotContain(IngressService);
      return;
    }

    string committed = appHost.Configuration["Parameters:ingress-port"].ShouldNotBeNull();
    int.TryParse(committed, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int port).ShouldBeTrue(committed);
    port.ShouldBeInRange(1, 65535);
    ingressPort.Default.ShouldNotBeNull().GetDefaultValue().ShouldBe(committed);
  }

  private static async Task PublishInProcAsync(string outputDirectory)
  {
    await using IDistributedApplicationTestingBuilder appHost =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--operation", "publish", "--step", "publish-compose", "--output-path", outputDirectory, SigNozUrlArgument, SecondaryOtlpEndpointArgument],
        // The testing builder defaults to Development; `aspire publish` defaults to Production.
        (_, settings) => settings.EnvironmentName = "Production");

    await using DistributedApplication app = await appHost.BuildAsync();
    await app.RunAsync();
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
    [.. Services.Children.Keys.Select(key => ((YamlScalarNode)key).Value!)];

  private static YamlMappingNode Service(string name) =>
    (YamlMappingNode)Services.Children[new YamlScalarNode(name)];

  private static Dictionary<string, string> ServiceEnvironment(string service) =>
    Service(service).Children.TryGetValue(new YamlScalarNode("environment"), out YamlNode? node)
      ? ((YamlMappingNode)node).Children.ToDictionary(pair => ((YamlScalarNode)pair.Key).Value!, pair => ((YamlScalarNode)pair.Value).Value ?? "")
      : [];

  private static List<string> Sequence(YamlMappingNode node, string key) =>
    node.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? value)
      ? [.. ((YamlSequenceNode)value).Children.Select(item => ((YamlScalarNode)item).Value ?? "")]
      : [];

  // scheme://user:password@host — group 1 is the password.
  [GeneratedRegex(@"://[^/:@\s]+:([^@\s]+)@")]
  private static partial Regex UriCredential();

  private static string? Scalar(YamlMappingNode node, string key) =>
    node.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? value) ? ((YamlScalarNode)value).Value : null;
}
