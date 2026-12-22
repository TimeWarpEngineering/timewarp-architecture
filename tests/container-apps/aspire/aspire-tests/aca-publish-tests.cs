#region Purpose
// Production-safety guard over the Azure Container Apps publish output: runs the
// AppHost's publish pipeline with Publish:Target=aca and inspects the generated Bicep.
// One partial class across files: secrets/data facts in aca-publish-secrets-tests.cs, publish and
// Bicep parsing in aca-publish-bicep-parsing.cs. One class keeps one publish per run.
#endregion

#region Design
// Same two-source shape as compose-publish-tests and kubernetes-publish-tests. By default SetupOnce
// runs the publish pipeline in-proc (step publish-azure-environment, Production environment) into a
// temp directory. Publishing Azure only WRITES Bicep — no images, no Azure credentials, no
// subscription, no AppHost run — so the suite runs on any CI runner. When TIMEWARP_ACA_OUTPUT names a
// directory, the facts inspect THAT output instead: `dev publish aca` runs the real `aspire publish`
// CLI and points this suite at its output, so CI checks the exact files it uploads.
// Bicep is read as text, not compiled: the bicep CLI is not guaranteed on a runner, and the shapes
// Aspire emits are regular (one `resource ... 'Microsoft.App/containerApps@…'` per compute module,
// `env: [ { name: '…' value|secretRef: … } ]`, `secrets: [ … ]`, `@secure() param …`). Arrays are
// sliced by bracket matching outside quoted strings.
// Rule set = the Compose/Kubernetes rules plus the two ACA-specific ones:
// exactly one container app has external ingress: the YARP ingress, or web-server without the
// yarp flag;
// no Aspire dashboard: Aspire emits it as a managedEnvironments/dotNetComponents resource of
// componentType AspireDashboard on a public URL unless WithDashboard(false);
// no mock auth; no app runs as Development/Testing (browser-log forwarding and the REPL are
// Development-only);
// secrets: every secret-shaped env var reads a container-app secret (secretRef), every secret is a
// Key Vault reference or a @secure() parameter (never a literal), and every secret-shaped
// parameter is @secure() with no default;
// Postgres is an Azure Database for PostgreSQL Flexible Server with password auth whose
// connection string web-server reads from Key Vault — never a postgres container app, and no
// Azure Files share (managedEnvironments/storages) anywhere;
// the postgres-derived secrets are PINNED: web-server carries exactly the Key Vault-backed
// connection string plus the two copies Aspire's WithReference emits from the @secure() password
// parameter (postgres-db-password, postgres-db-uri), and no other app carries any. A new copy of
// the password is then a deliberate edit here, not a silent widening;
// the Flexible Server firewall is PINNED to Aspire's single AllowAllAzureIps rule (0.0.0.0–0.0.0.0:
// any Azure-hosted IP, any tenant — the password is the barrier). Any other or wider rule in the
// published Bicep fails — including one declared in a loop or nested (a raw occurrence count of
// firewallRules / startIpAddress backs up the parsed declaration); the operator's migration rule is created and deleted by hand, never in code.
// Ingress: each container app's `ingress: { … }` block is sliced and its `external` field read; an
// ingress block without `external` fails rather than defaulting to internal.
// Every rule is conditional on what the template flags emitted (no web/postgres → their rules skip).
// The Flexible Server pin compiles only with web and postgres (postgres is declared inside the web
// block). The ingress passkey-host fact compiles only with web and yarp; without yarp the web-server
// passkey-host fact checks web-server's own host instead.
// State DevTools is run-mode only: no timewarp-devtools resource, no timewarp-dev-tools resource
// (the app's DevTools host, task 595), and no TIMEWARP_STATE_DEVTOOLS_ENDPOINT anywhere in the output. Nor any inspector CORS
// variable (TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS, TimeWarp__State__DevTools__CorsOrigins).
// SigNoz is run-mode only: the in-proc publish passes Observability:SigNoz:Url, and the
// Bicep still does not name signoz. Without that argument the absence check would pass even if
// the run-mode gate were removed.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal partial class AcaPublish_Given_
{
  internal const string OutputEnvironmentVariable = "TIMEWARP_ACA_OUTPUT";
  private const string IngressApp = "ingress";
  private const string WebServerApp = "web-server";
  private const string SigNozUrlArgument = "--Observability:SigNoz:Url=https://observability.example";
  private const string SecondaryOtlpEndpointArgument = "--Observability:SigNoz:OtlpEndpoint=https://otlp.example:4318";
  private const string PostgresModule = "postgres";

  private static string OutputDirectory = null!;
  private static bool OwnsOutputDirectory;
  private static Dictionary<string, string> Modules = null!;
  private static List<ContainerApp> ContainerApps = null!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AcaPublish_Given_>();

  public static async Task SetupOnce()
  {
    string? provided = Environment.GetEnvironmentVariable(OutputEnvironmentVariable);
    if (string.IsNullOrWhiteSpace(provided))
    {
      OutputDirectory = Directory.CreateTempSubdirectory("aca-publish-").FullName;
      OwnsOutputDirectory = true;
      await PublishInProcAsync(OutputDirectory);
    }
    else
    {
      OutputDirectory = Path.GetFullPath(provided);
    }

    File.Exists(Path.Combine(OutputDirectory, "main.bicep")).ShouldBeTrue($"publish produced no main.bicep in {OutputDirectory}");
    Modules = Directory.EnumerateFiles(OutputDirectory, "*.bicep", SearchOption.AllDirectories)
      .ToDictionary(path => Path.GetRelativePath(OutputDirectory, path).Replace('\\', '/'), File.ReadAllText);
    ContainerApps = [.. Modules.SelectMany(moduleKeyValuePair => ParseContainerApps(moduleKeyValuePair.Key, moduleKeyValuePair.Value))];
    ContainerApps.ShouldNotBeEmpty();
  }

  public static Task CleanUpOnce()
  {
    if (OwnsOutputDirectory && Directory.Exists(OutputDirectory))
    {
      Directory.Delete(OutputDirectory, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static async Task Publish_Should_OnlyExposeTheIngressOutsideTheEnvironment()
  {
    string? publicApp = ContainerApps.Any(containerApp => containerApp.Name == IngressApp) ? IngressApp
      : ContainerApps.Any(containerApp => containerApp.Name == WebServerApp) ? WebServerApp
      : null;
    foreach (ContainerApp containerApp in ContainerApps)
    {
      bool expected = containerApp.Name == publicApp;
      if (containerApp.Ingress is { } ingress)
      {
        string external = Field(ingress, "external").ShouldNotBeNull($"container app '{containerApp.Name}' has an ingress block without an `external` field");
        external.ShouldBeOneOf(["true", "false"], $"container app '{containerApp.Name}' ingress external is '{external}', not a literal");
        (external == "true").ShouldBe(expected, $"container app '{containerApp.Name}' external ingress is {external}; only '{publicApp}' may be external");
      }
      else
      {
        expected.ShouldBeFalse($"container app '{containerApp.Name}' has no ingress block; it must be the external app");
      }

      containerApp.Text.ShouldNotContain("additionalPortMappings", Case.Sensitive, $"container app '{containerApp.Name}' opens extra ports");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoDashboard()
  {
    foreach ((string module, string text) in Modules)
    {
      text.ShouldNotContain("dotNetComponents", Case.Insensitive, $"{module} declares a dotNetComponents resource (the Aspire dashboard)");
      text.ShouldNotContain("AspireDashboard", Case.Insensitive, $"{module} declares the Aspire dashboard");
    }

    ContainerApps.ShouldNotContain(containerApp => containerApp.Name.Contains("dashboard", StringComparison.OrdinalIgnoreCase));

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoStateDevTools()
  {
    foreach ((string module, string text) in Modules)
    {
      text.ShouldNotContain("timewarp-devtools", Case.Insensitive, $"{module} declares State DevTools");
      text.ShouldNotContain("timewarp-dev-tools", Case.Insensitive, $"{module} declares the DevTools host");
      text.ShouldNotContain("dev-tools-host", Case.Insensitive, $"{module} declares the DevTools host");
      text.ShouldNotContain("TIMEWARP_STATE_DEVTOOLS_ENDPOINT", Case.Insensitive, $"{module} points at State DevTools");
      text.ShouldNotContain("DEVTOOLS_CORS_ORIGINS", Case.Insensitive, $"{module} carries the State DevTools CORS list");
      text.ShouldNotContain("DevTools__CorsOrigins", Case.Insensitive, $"{module} carries the State DevTools CORS list");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_HaveNoSigNoz()
  {
    foreach ((string module, string text) in Modules)
    {
      text.ShouldNotContain("signoz", Case.Insensitive, $"{module} declares SigNoz");
      text.ShouldNotContain("SecondaryOtlp", Case.Insensitive, $"{module} forwards a secondary OTLP setting");
      text.ShouldNotContain("otlp.example", Case.Insensitive, $"{module} carries the secondary OTLP endpoint");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NeverEnableMockAuth()
  {
    foreach ((string module, string text) in Modules)
    {
      text.ShouldNotContain("UseMock", Case.Insensitive, $"{module} carries a mock-auth setting");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NotRunAnyAppAsDevelopmentOrTesting()
  {
    foreach (ContainerApp containerApp in ContainerApps)
    {
      foreach (EnvironmentEntry environmentEntry in containerApp.Environment.Where(environmentEntry => environmentEntry.Name is "ASPNETCORE_ENVIRONMENT" or "DOTNET_ENVIRONMENT"))
      {
        new[] { "'Development'", "'Testing'" }.ShouldNotContain(
          environment => string.Equals(environment, environmentEntry.Expression, StringComparison.OrdinalIgnoreCase), $"{containerApp.Name}:{environmentEntry.Name}={environmentEntry.Expression}");
      }
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_NotLogBelowInformation()
  {
    foreach (ContainerApp containerApp in ContainerApps)
    {
      foreach (EnvironmentEntry environmentEntry in containerApp.Environment.Where(environmentEntry => environmentEntry.Name.StartsWith("Logging__LogLevel__", StringComparison.OrdinalIgnoreCase)))
      {
        new[] { "'Debug'", "'Trace'" }.ShouldNotContain(
          level => string.Equals(level, environmentEntry.Expression, StringComparison.OrdinalIgnoreCase), $"{containerApp.Name}:{environmentEntry.Name}={environmentEntry.Expression}");
      }
    }

    await Task.CompletedTask;
  }
}
