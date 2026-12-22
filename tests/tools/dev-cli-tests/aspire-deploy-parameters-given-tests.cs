#region Purpose
// Gates deploy-parameter resolution (env var, user secret, appsettings), agreement with the AppHost's value-less parameters and its committed appsettings.json Parameters, and the aca subscription source selection.
#endregion

#region Design
// KubernetesRequiredParameters_Should_MatchTheAppHostsValuelessParameters: Every AddParameter names a constants.cs identifier first, so the value-less scan below cannot miss a literal or named-argument form.
#endregion

namespace AspireDeploy_;

internal partial class DeployParameters_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DeployParameters_Given_>();

  private const string AppHost = "/repo/app-host.csproj";

  private static string? NoEnvironment(string _) => null;

  public static Task Kubernetes_Should_RequireTheValuelessAppHostParameters()
  {
    AspireDeployParameters.RequiredParameters(AspireDeploy.KubernetesDeployTarget)
      .ShouldBe(["k8s-namespace", "helm-release-name", "registry-endpoint", "registry-repository"]);
    AspireDeployParameters.RequiredParameters(AspireDeploy.ComposeDeployTarget).ShouldBeEmpty();
    AspireDeployParameters.RequiredParameters(AspireDeploy.ContainerAppsDeployTarget).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task UserSecrets_Should_ResolveEveryParameter()
  {
    const string output =
      "Parameters:postgres-password = secret\nParameters:k8s-namespace = timewarp-architecture\nParameters:helm-release-name = twa\n"
      + "parameters:registry-endpoint = localhost:5001\nParameters:registry-repository = timewarp-architecture\n";
    DeployParameterResolution deployParameterResolution = AspireDeployParameters.ResolveParameters(AspireDeploy.KubernetesDeployTarget, NoEnvironment, true, output);

    deployParameterResolution.Missing.ShouldBeEmpty();
    deployParameterResolution.Resolved.Select(resolvedDeployParameter => $"{resolvedDeployParameter.Name}={resolvedDeployParameter.Value}").ShouldBe(
      ["k8s-namespace=timewarp-architecture", "helm-release-name=twa", "registry-endpoint=localhost:5001", "registry-repository=timewarp-architecture"]);
    deployParameterResolution.Resolved.ShouldAllBe(resolvedDeployParameter => resolvedDeployParameter.Source == "AppHost user secret");
    return Task.CompletedTask;
  }

  public static Task EnvironmentVariable_Should_BeatTheUserSecret()
  {
    DeployParameterResolution deployParameterResolution = AspireDeployParameters.ResolveParameters(
      AspireDeploy.KubernetesDeployTarget,
      name => name == "Parameters__k8s-namespace" ? " from-env " : null,
      true,
      "Parameters:k8s-namespace = from-secret\n");

    ResolvedDeployParameter nsResolvedDeployParameter = deployParameterResolution.Resolved.Single();
    nsResolvedDeployParameter.Value.ShouldBe("from-env");
    nsResolvedDeployParameter.Source.ShouldContain("Parameters__k8s-namespace environment variable");
    deployParameterResolution.Missing.ShouldBe(["helm-release-name", "registry-endpoint", "registry-repository"]);
    return Task.CompletedTask;
  }

  public static Task NothingSet_Should_ListEveryMissingParameter()
  {
    AspireDeployParameters.ResolveParameters(AspireDeploy.KubernetesDeployTarget, NoEnvironment, false, "").Missing
      .ShouldBe(["k8s-namespace", "helm-release-name", "registry-endpoint", "registry-repository"]);
    AspireDeployParameters.ResolveParameters(AspireDeploy.KubernetesDeployTarget, _ => "  ", true, "Parameters:k8s-namespace = \n").Missing.Count.ShouldBe(4);
    AspireDeployParameters.ResolveParameters(AspireDeploy.ComposeDeployTarget, NoEnvironment, false, "").Resolved.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task MissingParameterRefusal_Should_GiveThePwshCommandForEach()
  {
    string text = string.Join('\n', AspireDeployParameters.BuildMissingParameterLines(AppHost, AspireDeploy.KubernetesDeployTarget, ["k8s-namespace", "registry-endpoint"]));

    text.ShouldContain("Missing deploy parameters for kubernetes: k8s-namespace, registry-endpoint.");
    text.ShouldContain("Parameters section of the AppHost appsettings.json");
    text.ShouldContain("dotnet user-secrets set 'Parameters:k8s-namespace' '<value>' --project '/repo/app-host.csproj'");
    text.ShouldContain("dotnet user-secrets set 'Parameters:registry-endpoint' '<value>' --project '/repo/app-host.csproj'");
    text.ShouldContain("${env:Parameters__k8s-namespace} = '<value>'");
    text.ShouldNotContain("export ");
    text.ShouldNotContain("helm-release-name");
    return Task.CompletedTask;
  }

  public static Task EnvironmentLookup_Should_IgnoreCaseLikeConfiguration()
  {
    Func<string, string?> environment = AspireDeployParameters.CaseInsensitiveEnvironment(
      new Dictionary<string, string> { ["PARAMETERS__K8S-NAMESPACE"] = "upper", ["Parameters__helm-release-name"] = "exact", ["parameters__helm-release-name"] = "lower" });

    environment("Parameters__k8s-namespace").ShouldBe("upper");
    environment("Parameters__helm-release-name").ShouldBe("exact");
    environment("Parameters__registry-endpoint").ShouldBeNull();
    AspireDeployParameters.ResolveParameters(AspireDeploy.KubernetesDeployTarget, environment, false, "").Missing.ShouldBe(["registry-endpoint", "registry-repository"]);
    return Task.CompletedTask;
  }

  public static Task UnreadableUserSecrets_Should_BeReportedBeforeTheMissingList()
  {
    DeployParameterResolution nothingDeployParameterResolution = AspireDeployParameters.ResolveParameters(AspireDeploy.KubernetesDeployTarget, NoEnvironment, false, "");
    string[] problems = AspireDeployParameters.CollectParameterProblems(AppHost, AspireDeploy.KubernetesDeployTarget, nothingDeployParameterResolution, "MSB4025: The project file could not be loaded.");

    problems.Length.ShouldBe(2);
    problems[0].ShouldContain("Could not read the AppHost user secrets");
    problems[0].ShouldContain("MSB4025: The project file could not be loaded.");
    problems[1].ShouldContain("Missing deploy parameters for kubernetes");
    AspireDeployParameters.CollectParameterProblems(AppHost, AspireDeploy.KubernetesDeployTarget, nothingDeployParameterResolution, null).Single().ShouldContain("Missing deploy parameters");
    AspireDeployParameters.CollectParameterProblems(AppHost, AspireDeploy.KubernetesDeployTarget, new([], []), "failed").ShouldBeEmpty();
    AspireDeployCluster.FirstLine("\n  first \nsecond", "fallback").ShouldBe("first");
    AspireDeployCluster.FirstLine(" \n", "fallback").ShouldBe("fallback");
    return Task.CompletedTask;
  }

  public static Task KubernetesRequiredParameters_Should_MatchTheAppHostsValuelessParameters()
  {
    string appHostDirectory = AppHostDirectory();
    string program = AppHostSource(appHostDirectory);
    string publishTarget = File.ReadAllText(Path.Combine(appHostDirectory, "publish-target.cs"));
    Dictionary<string, string> constants = ConstantPattern()
      .Matches(File.ReadAllText(Path.Combine(appHostDirectory, "constants.cs")))
      .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);
    string[] Valueless(string text) =>
      [.. ValuelessParameterPattern().Matches(text).Select(match => constants[match.Groups[1].Value])];

    int branchStart = publishTarget.IndexOf("if (string.Equals(publishTarget, KubernetesPublishTarget", StringComparison.Ordinal);
    int branchEnd = publishTarget.IndexOf("else if (string.Equals(publishTarget, ContainerAppsPublishTarget", StringComparison.Ordinal);
    branchStart.ShouldBeGreaterThan(0);
    branchEnd.ShouldBeGreaterThan(branchStart);

    NonIdentifierParameterPattern().Matches(program).ShouldBeEmpty();

    Valueless(publishTarget[branchStart..branchEnd]).ShouldBe(AspireDeployParameters.RequiredParameters(AspireDeploy.KubernetesDeployTarget), ignoreOrder: true);
    Valueless(program).ShouldBe(
      [.. AspireDeployParameters.RequiredParameters(AspireDeploy.KubernetesDeployTarget), .. AspireDeploySecrets.SecretParameters(AspireDeploy.ContainerAppsNeonDeployTarget)],
      ignoreOrder: true);
    return Task.CompletedTask;
  }

  [System.Text.RegularExpressions.GeneratedRegex(@"const\s+string\s+(\w+)\s*=\s*""([^""]*)""")]
  private static partial System.Text.RegularExpressions.Regex ConstantPattern();

  [System.Text.RegularExpressions.GeneratedRegex(@"AddParameter\(\s*(\w+)\s*(?:\)|,\s*secret\s*:)")]
  private static partial System.Text.RegularExpressions.Regex ValuelessParameterPattern();

  [System.Text.RegularExpressions.GeneratedRegex(@"AddParameter\(\s*(?!\w+\s*[,)])")]
  private static partial System.Text.RegularExpressions.Regex NonIdentifierParameterPattern();

  private static string AppHostSource(string appHostDirectory) =>
    string.Concat(
      Directory.EnumerateFiles(appHostDirectory, "*.cs", SearchOption.TopDirectoryOnly)
        .Order(StringComparer.Ordinal)
        .Select(File.ReadAllText));

  private static string AppHostDirectory()
  {
    for (DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory); directoryInfo is not null; directoryInfo = directoryInfo.Parent)
    {
      string candidate = Path.Combine(directoryInfo.FullName, "source", "container-apps", "aspire", "projects", "aspire-app-host");
      if (File.Exists(Path.Combine(candidate, "program.cs")))
      {
        return candidate;
      }
    }

    throw new DirectoryNotFoundException("aspire-app-host not found above the test output directory.");
  }

  private static AppSettingsFile AppSettings(string fileName, string parameters) =>
    new(fileName, $"{{ \"Logging\": {{}}, \"Parameters\": {{ {parameters} }} }}");

  public static Task AppSettings_Should_ResolveWhatNoSecretOrVariableSets()
  {
    AppSettingsFile appSettingsFile = AppSettings(
      "appsettings.json",
      "\"k8s-namespace\": \"my-app\", \"helm-release-name\": \"my-app\", \"registry-endpoint\": \"localhost:5001\", \"registry-repository\": \"my-app\"");
    DeployParameterResolution deployParameterResolution = AspireDeployParameters.ResolveParameters(AspireDeploy.KubernetesDeployTarget, NoEnvironment, true, "", [appSettingsFile]);

    deployParameterResolution.Missing.ShouldBeEmpty();
    deployParameterResolution.Resolved.Select(resolvedDeployParameter => $"{resolvedDeployParameter.Name}={resolvedDeployParameter.Value}").ShouldBe(
      ["k8s-namespace=my-app", "helm-release-name=my-app", "registry-endpoint=localhost:5001", "registry-repository=my-app"]);
    deployParameterResolution.Resolved.ShouldAllBe(resolvedDeployParameter => resolvedDeployParameter.Source == "AppHost appsettings.json");
    string.Join('\n', AspireDeployParameters.BuildParameterLines(deployParameterResolution.Resolved))
      .ShouldContain("Parameter:   k8s-namespace=my-app (from the AppHost appsettings.json)");
    return Task.CompletedTask;
  }

  public static Task NeonSecrets_Should_ComeFromEnvOrUserSecretsAndNeverAppSettings()
  {
    const string committed = "Host=committed;Password=s3cret-value";
    AppSettingsFile appSettingsFile = AppSettings("appsettings.json", $"\"neon-pooled-connection-string\": \"{committed}\"");
    SecretResolution secretResolution = AspireDeploySecrets.ResolveSecrets(
      AspireDeploySecrets.SecretParameters(AspireDeploy.ContainerAppsNeonDeployTarget),
      name => name == "Parameters__neon-pooled-connection-string" ? "from-env" : null,
      true,
      "Parameters:neon-direct-connection-string = from-secret\n",
      [appSettingsFile]);

    secretResolution.CommittedToAppSettings.ShouldBe([AspireDeploySecrets.NeonPooledConnectionStringParameter]);
    secretResolution.Missing.ShouldBeEmpty();
    secretResolution.Resolved.Select(resolvedDeployParameter => $"{resolvedDeployParameter.Name}={resolvedDeployParameter.Value}").ShouldBe(
    [
      "neon-pooled-connection-string=from-env",
      "neon-direct-connection-string=from-secret",
    ]);
    secretResolution.Resolved.ShouldNotContain(resolvedDeployParameter => resolvedDeployParameter.Value == committed);

    string problems = string.Join('\n', AspireDeploySecrets.CollectSecretProblems(AppHost, AspireDeploy.ContainerAppsNeonDeployTarget, secretResolution, null));
    problems.ShouldContain("never be committed");
    problems.ShouldNotContain("s3cret-value");
    problems.ShouldNotContain("from-env");
    problems.ShouldNotContain("from-secret");

    SecretResolution missingSecretResolution = AspireDeploySecrets.ResolveSecrets(
      AspireDeploySecrets.SecretParameters(AspireDeploy.ContainerAppsNeonDeployTarget), NoEnvironment, true, "");
    string missingText = string.Join('\n', AspireDeploySecrets.CollectSecretProblems(AppHost, AspireDeploy.ContainerAppsNeonDeployTarget, missingSecretResolution, null));
    missingText.ShouldContain("Missing Neon connection strings for aca-neon");
    missingText.ShouldContain("dotnet user-secrets set 'Parameters:neon-pooled-connection-string'");
    missingText.ShouldContain("dotnet user-secrets set 'Parameters:neon-direct-connection-string'");
    missingText.ShouldContain("Do not commit them in appsettings.json.");
    missingText.ShouldNotContain("s3cret-value");

    string plan = string.Join('\n', AspireDeployText.BuildDeployPlanLines(
      AppHost, AspireDeploy.ContainerAppsNeonDeployTarget, "subscription: example", [], secretResolution.Resolved));
    plan.ShouldContain("Publish:Target=aca-neon");
    plan.ShouldNotContain("from-env");
    plan.ShouldNotContain("from-secret");
    plan.ShouldNotContain("neon-pooled");
    plan.ShouldNotContain("neon-direct");

    Dictionary<string, string> environment = [];
    AspireDeployEnvironment.AddSecretParameterEnvironment(environment, secretResolution.Resolved, _ => null);
    environment.Select(keyValuePair => keyValuePair.Key).ShouldBe(
    [
      "Parameters__neon-pooled-connection-string",
      "Parameters__neon-direct-connection-string",
    ]);
    environment["Parameters__neon-pooled-connection-string"].ShouldBe("from-env");
    environment["Parameters__neon-direct-connection-string"].ShouldBe("from-secret");
    return Task.CompletedTask;
  }

  public static Task ResolutionOrder_Should_BeVariableThenSecretThenEnvironmentFileThenAppSettings()
  {
    AppSettingsFile productionAppSettingsFile = AppSettings("appsettings.Production.json", "\"helm-release-name\": \"from-production\", \"registry-endpoint\": \"from-production\"");
    AppSettingsFile appSettingsFile = AppSettings(
      "appsettings.json",
      "\"k8s-namespace\": \"from-appsettings\", \"helm-release-name\": \"from-appsettings\", \"registry-endpoint\": \"from-appsettings\", \"registry-repository\": \"from-appsettings\"");
    DeployParameterResolution deployParameterResolution = AspireDeployParameters.ResolveParameters(
      AspireDeploy.KubernetesDeployTarget,
      name => name == "Parameters__k8s-namespace" ? "from-env" : null,
      true,
      "Parameters:k8s-namespace = from-secret\nParameters:helm-release-name = from-secret\n",
      [productionAppSettingsFile, appSettingsFile]);

    deployParameterResolution.Missing.ShouldBeEmpty();
    deployParameterResolution.Resolved.Select(resolvedDeployParameter => $"{resolvedDeployParameter.Name}={resolvedDeployParameter.Value} ({resolvedDeployParameter.Source})").ShouldBe(
    [
      "k8s-namespace=from-env (Parameters__k8s-namespace environment variable)",
      "helm-release-name=from-secret (AppHost user secret)",
      "registry-endpoint=from-production (AppHost appsettings.Production.json)",
      "registry-repository=from-appsettings (AppHost appsettings.json)",
    ]);
    AspireDeployParameters.AppSettingsFileNames().ShouldBe(["appsettings.Production.json", "appsettings.json"]);
    return Task.CompletedTask;
  }

  public static Task AppSettingsParameter_Should_ReadLikeJsonConfiguration()
  {
    AspireDeployParameters.ParseAppSettingsParameter("{ \"parameters\": { \"K8S-NAMESPACE\": \" my-app \" } }", "k8s-namespace").ShouldBe("my-app");
    AspireDeployParameters.ParseAppSettingsParameter("{ // comment\n \"Parameters\": { \"k8s-namespace\": \"a\", \"k8s-namespace\": \"b\", } }", "k8s-namespace").ShouldBe("b");
    AspireDeployParameters.ParseAppSettingsParameter("{ \"Parameters\": { \"k8s-namespace\": \" \" } }", "k8s-namespace").ShouldBeNull();
    AspireDeployParameters.ParseAppSettingsParameter("{ \"Parameters\": { \"other\": \"x\" } }", "k8s-namespace").ShouldBeNull();
    AspireDeployParameters.ParseAppSettingsParameter("{ \"Logging\": {} }", "k8s-namespace").ShouldBeNull();
    AspireDeployParameters.ParseAppSettingsParameter("{ not json", "k8s-namespace").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task BlankAppSettingsValue_Should_StillBeReportedMissing()
  {
    AppSettingsFile appSettingsFile = AppSettings("appsettings.json", "\"registry-endpoint\": \"\"");
    AspireDeployParameters.ResolveParameters(AspireDeploy.KubernetesDeployTarget, NoEnvironment, true, "", [appSettingsFile]).Missing
      .ShouldBe(["k8s-namespace", "helm-release-name", "registry-endpoint", "registry-repository"]);
    return Task.CompletedTask;
  }

  public static Task AppHostAppSettings_Should_CommitEveryKubernetesRequiredParameter()
  {
    string appHostDirectory = AppHostDirectory();
    AppSettingsFile appSettingsFile = new("appsettings.json", File.ReadAllText(Path.Combine(appHostDirectory, "appsettings.json")));
    DeployParameterResolution deployParameterResolution = AspireDeployParameters.ResolveParameters(AspireDeploy.KubernetesDeployTarget, NoEnvironment, false, "", [appSettingsFile]);

    deployParameterResolution.Missing.ShouldBeEmpty();
    deployParameterResolution.Resolved.Single(resolvedDeployParameter => resolvedDeployParameter.Name == "registry-endpoint").Value.ShouldBe("localhost:5001");
    deployParameterResolution.Resolved.Where(resolvedDeployParameter => resolvedDeployParameter.Name != "registry-endpoint")
      .ShouldAllBe(resolvedDeployParameter => resolvedDeployParameter.Value == "timewarp-architecture");
    return Task.CompletedTask;
  }

  public static Task PreflightReport_Should_CollectEveryProblemOnce()
  {
    string[] report = AspireDeployText.BuildPreflightReport("dev deploy", ["first", "second"]);
    report.ShouldBe(["dev deploy preflight failed (2 problems); nothing was run:", "- first", "- second"]);
    return Task.CompletedTask;
  }
}
