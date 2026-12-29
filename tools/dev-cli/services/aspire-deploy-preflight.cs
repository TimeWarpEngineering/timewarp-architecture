#region Purpose
// Process half of the `dev deploy` / `dev deprovision` / `dev open` / `dev deploy migrate` preflight: the aspire, helm,
// kubectl and az probes.
#endregion

#region Design
// Kept apart from services/deploy/ so that folder stays pure for dev-cli-tests (same split as
// aspire-cli.cs / aspire-run.cs). Probes only read: `aspire --version` (refuse below 17.0; warn
// when older than Directory.Packages.props <AspireVersion>), `helm version --short`,
// `kubectl config current-context`, `kubectl get --raw /version`, `kind get clusters`, an HTTP GET of
// the registry's /v2/, `az account show`, `dotnet user-secrets list --project <apphost>`, and the
// AppHost's appsettings.Production.json / appsettings.json (read as text; parsed by the pure half). Each process
// probe is bounded by AspireDeployCluster.ProbeTimeout (a timed-out probe is a refusal saying so). Nothing here
// deploys, creates a cluster or calls a container CLI. The kubernetes target needs Helm 4.2+ (Aspire's
// helm upgrade --install), a current kubectl context whose API answers (printed so the operator sees
// where the deploy goes), for a kind context the kind cluster, and for `dev deploy` (requireParameters)
// every required deploy parameter plus — on kind — a registry answering at registry-endpoint (task
// 286). RegistryAnswersAsync counts any HTTP response, a 401 included, as answering: a registry that
// requires auth is still listening. `dev deprovision` resolves the parameters too but only forwards
// the ones set. This file only
// gathers probe results; which refusals they produce, and their precedence, is decided by the pure
// AspireDeployParameters/Secrets/Cluster Collect*Problems (tested). Kubernetes problems are collected into one report instead of
// stopping at the first; aca needs `az login` and prints the
// subscription and its source (Azure__SubscriptionId, else the AppHost user secret
// Azure:SubscriptionId, else the az CLI's). Aspire deploy runs as Production and does not load user
// secrets, so the user-secret subscription, location and resource group are copied into the child
// environment when those variables are unset. An environment value is inherited and not rewritten
// (task 070-007, task 317);
// compose needs none of these and reports the container runtime Aspire will use
// (ASPIRE_CONTAINER_RUNTIME). Every deploy target copies the passkey host and four Entra parameters
// from user secrets when unset. PublishEnvironment passes the same set to aspire publish. Only deploy
// requires a real secret with a client id. For aca-neon we warn when the pooled host's AWS region is
// far from Azure:Location (task 393). The warning does not refuse and does not print the string.
// Which probes run is the verb's PreflightScope (task 287): dev open and
// dev deploy migrate skip the aspire and helm checks (they run neither) and the registry probe, and keep
// the cluster checks (the context answers, the kind cluster exists). aca migrate keeps `az login`.
// aca-neon migrate skips it and resolves only the direct Neon connection string. They also read
// single parameters / user secrets here (ResolveParameterAsync, ReadUserSecretAsync) with the same
// precedence as dev deploy.
#endregion

namespace DevCli.Services;

internal sealed record DeployPreflight(
  string RepoRoot, string AppHostProject, DeployTarget DeployTarget, string Detail, IReadOnlyDictionary<string, string> AspireEnvironment,
  IReadOnlyList<ResolvedDeployParameter> Parameters, string? KubectlContext = null, string? AzureSubscriptionId = null,
  IReadOnlyList<ResolvedDeployParameter>? Secrets = null, string? CustomHost = null, string[]? CustomHosts = null);

internal static class AspireDeployPreflight
{
  internal static async Task<DeployPreflight?> RunAsync(ITerminal terminal, string verb, string? targetName, PreflightScope preflightScope, CancellationToken cancellationToken)
  {
    bool requireParameters = preflightScope.RequireParameters;
    string? repoRoot = Git.FindRoot();
    if (repoRoot is null)
    {
      return Fail(terminal, "Error: could not find repository root.");
    }

    if ((preflightScope == PreflightScope.DeployPreflightScope || preflightScope == PreflightScope.MigratePreflightScope)
      && !AppFeatures.RequireMigrationHistory(terminal, repoRoot))
    {
      return null;
    }

    DeployTarget? deployTarget = AspireDeploy.ResolveTarget(targetName);
    if (deployTarget is null)
    {
      return Fail(terminal, $"Error: {AspireDeploy.UnknownTargetMessage(targetName!)}");
    }

    string appHostProject = Path.GetFullPath(Path.Combine(repoRoot, AspireRun.AppHostProject));
    if (!File.Exists(appHostProject))
    {
      return Fail(terminal, $"Error: AppHost project not found at {appHostProject}.");
    }

    if (preflightScope.RequireAspire)
    {
      AspireCli.AspireCliVersionReport aspireCliVersionReport = await AspireCli.ValidateVersionAsync(
        repoRoot, AspireDeploy.MinimumCliVersion, $"`{verb}`", cancellationToken);
      string? versionError = aspireCliVersionReport.BlockingError(enforceMinimum: true);
      if (versionError is not null)
      {
        return Fail(terminal, $"Error: {versionError}");
      }

      if (aspireCliVersionReport.Warning is not null)
      {
        terminal.WriteLine(aspireCliVersionReport.Warning.Yellow());
      }
    }

    string detail;
    string? kubectlContext = null;
    string? azureSubscriptionId = null;
    Dictionary<string, string> aspireEnvironment = [];
    string[] parameterProblems = [];
    DeployParameterResolution deployParameterResolution = new([], []);
    string[] secretNames = AspireDeploySecrets.SecretParameters(deployTarget, preflightScope);
    bool readUserSecrets = preflightScope == PreflightScope.DeployPreflightScope
      || AspireDeploy.ProbesAzureAccount(deployTarget, preflightScope)
      || AspireDeployParameters.RequiredParameters(deployTarget).Length > 0
      || (secretNames.Length > 0 && requireParameters);
    CommandOutput? secretsCommandOutput = null;
    if (readUserSecrets)
    {
      secretsCommandOutput = await ProbeAsync("dotnet", AspireDeployParameters.BuildUserSecretsListArguments(appHostProject), cancellationToken);
    }

    string? secretsFailure = secretsCommandOutput switch
    {
      null when readUserSecrets => "dotnet is not on PATH",
      { TimedOut: true } => $"timed out after {AspireDeployCluster.ProbeTimeout.TotalSeconds:0}s",
      { Success: false } => $"exit {secretsCommandOutput.ExitCode}",
      _ => null,
    };

    if (AspireDeployParameters.RequiredParameters(deployTarget).Length > 0)
    {
      deployParameterResolution = AspireDeployParameters.ResolveParameters(
        deployTarget, AspireDeployParameters.CaseInsensitiveEnvironment(EnvironmentVariables()), secretsCommandOutput?.Success == true, secretsCommandOutput?.Stdout ?? "",
        ReadAppSettings(appHostProject));
      if (requireParameters)
      {
        parameterProblems = AspireDeployParameters.CollectParameterProblems(appHostProject, deployTarget, deployParameterResolution, secretsFailure);
      }
    }

    IReadOnlyList<ResolvedDeployParameter> resolvedSecrets = [];
    string[] secretProblems = [];
    if (secretNames.Length > 0 && requireParameters)
    {
      SecretResolution secretResolution = AspireDeploySecrets.ResolveSecrets(
        secretNames,
        AspireDeployParameters.CaseInsensitiveEnvironment(EnvironmentVariables()),
        secretsCommandOutput?.Success == true,
        secretsCommandOutput?.Stdout ?? "",
        ReadAppSettings(appHostProject));
      secretProblems = AspireDeploySecrets.CollectSecretProblems(appHostProject, deployTarget, secretResolution, secretsFailure);
      foreach (ResolvedDeployParameter secretResolvedDeployParameter in secretResolution.Resolved)
      {
        bool pooled = string.Equals(secretResolvedDeployParameter.Name, AspireDeploySecrets.NeonPooledConnectionStringParameter, StringComparison.Ordinal);
        secretProblems = [.. secretProblems, .. NeonConnection.Problems(secretResolvedDeployParameter.Name, secretResolvedDeployParameter.Value, pooled)];
      }

      resolvedSecrets = secretResolution.Resolved;
    }

    if (AspireDeploy.ProbesAzureAccount(deployTarget, preflightScope))
    {
      string[] azArguments = AspireDeployAzure.BuildAzureAccountArguments();
      CommandOutput? azCommandOutput = await ProbeAsync("az", azArguments, cancellationToken);
      AzureAccount? azureAccount = AspireDeployAzure.ParseAzureAccount(azCommandOutput?.Success == true, azCommandOutput?.Stdout ?? "");
      if (azureAccount is null)
      {
        return Fail(terminal, $"Error: {(azCommandOutput?.TimedOut == true ? AspireDeployCluster.ProbeTimedOutMessage("az", azArguments) : AspireDeployAzure.NoAzureLoginMessage)}");
      }

      string? environmentSubscription = Environment.GetEnvironmentVariable(AspireDeployAzure.AzureSubscriptionIdVariable);
      string? userSecretSubscription = AspireDeployParameters.ParseUserSecret(
        secretsCommandOutput?.Success == true, secretsCommandOutput?.Stdout ?? "", AspireDeployAzure.AzureSubscriptionIdConfigurationKey);
      AzureSubscriptionChoice azureSubscriptionChoice = AspireDeployAzure.ChooseAzureSubscription(environmentSubscription, userSecretSubscription, azureAccount);
      if (azureSubscriptionChoice.PassToAspire)
      {
        aspireEnvironment[AspireDeployAzure.AzureSubscriptionIdVariable] = azureSubscriptionChoice.SubscriptionId;
      }

      AspireDeployEnvironment.AddAzureUserSecretEnvironment(
        aspireEnvironment,
        AspireDeployParameters.CaseInsensitiveEnvironment(EnvironmentVariables()),
        secretsCommandOutput?.Success == true,
        secretsCommandOutput?.Stdout ?? "");

      detail = azureSubscriptionChoice.Detail;
      azureSubscriptionId = azureSubscriptionChoice.SubscriptionId;
    }
    else if (deployTarget == AspireDeploy.KubernetesDeployTarget)
    {
      string[] helmArguments = AspireDeployCluster.BuildHelmVersionArguments();
      CommandOutput? helmCommandOutput = preflightScope.RequireHelm ? await ProbeAsync("helm", helmArguments, cancellationToken) : null;
      string? helmError = !preflightScope.RequireHelm ? null : helmCommandOutput?.TimedOut == true
        ? AspireDeployCluster.ProbeTimedOutMessage("helm", helmArguments)
        : AspireDeployCluster.ValidateHelm(helmCommandOutput?.Success == true, helmCommandOutput?.Stdout ?? "");

      string[] contextArguments = AspireDeployCluster.BuildKubectlContextArguments();
      CommandOutput? kubectlCommandOutput = await ProbeAsync("kubectl", contextArguments, cancellationToken);
      string? context = AspireDeployCluster.ParseKubectlContext(kubectlCommandOutput?.Success == true, kubectlCommandOutput?.Stdout ?? "");
      string? contextError = kubectlCommandOutput?.TimedOut == true ? AspireDeployCluster.ProbeTimedOutMessage("kubectl", contextArguments) : null;

      string[] clusterProblems = context is null
        ? []
        : AspireDeployCluster.CollectClusterProblems(await ProbeClusterAsync(context, deployParameterResolution, preflightScope.ProbeRegistry, cancellationToken), appHostProject);

      string[] problems = AspireDeployCluster.CollectKubernetesProblems(parameterProblems, helmError, contextError, context, clusterProblems);
      if (problems.Length > 0)
      {
        return FailReport(terminal, verb, problems);
      }

      detail = preflightScope.RequireHelm ? $"kubectl context: {context} (helm {helmCommandOutput!.Stdout.Trim()})" : $"kubectl context: {context}";
      kubectlContext = context;
    }
    else if (deployTarget == AspireDeploy.ContainerAppsNeonDeployTarget)
    {
      detail = "Direct Neon connection (migrate does not use Azure or the pooled connection string)";
    }
    else
    {
      string runtime = AspireDeploy.ContainerRuntime(Environment.GetEnvironmentVariable(AspireDeploy.ContainerRuntimeVariable));
      detail = $"Container runtime: {runtime} ({AspireDeploy.ContainerRuntimeVariable} selects another)";
    }

    if (parameterProblems.Length > 0)
    {
      return FailReport(terminal, verb, parameterProblems);
    }

    if (secretProblems.Length > 0)
    {
      return FailReport(terminal, verb, secretProblems);
    }

    Func<string, string?> environment = AspireDeployParameters.CaseInsensitiveEnvironment(EnvironmentVariables());
    if (resolvedSecrets.Count > 0)
    {
      AspireDeployEnvironment.AddSecretParameterEnvironment(aspireEnvironment, resolvedSecrets, environment);
    }

    string? customHost = null;
    string[]? customHosts = null;
    if (AspireDeploy.IsAzureContainerApps(deployTarget)
      && (preflightScope == PreflightScope.DeployPreflightScope || preflightScope == PreflightScope.DeprovisionPreflightScope))
    {
      string variable = AspireDeployParameters.ParameterEnvironmentVariable(AspireDeployParameters.PasskeyRpHostParameter);
      string? value = environment(variable);
      if (string.IsNullOrWhiteSpace(value))
      {
        value = AspireDeployParameters.ParseUserSecret(secretsCommandOutput?.Success == true, secretsCommandOutput?.Stdout ?? "",
          AspireDeployParameters.ParameterConfigurationKey(AspireDeployParameters.PasskeyRpHostParameter));
      }

      try
      {
        customHost = TimeWarp.Architecture.Aspire.AcaHost.Parse(value);
        if (customHost is not null) aspireEnvironment[variable] = customHost;
      }
      catch (ArgumentException argumentException)
      {
        return FailReport(terminal, verb, [argumentException.Message]);
      }
    }

    if (preflightScope == PreflightScope.DeployPreflightScope)
    {
      AspireDeployEnvironment.CopyPublishParametersWhenUnset(
        aspireEnvironment, environment, secretsCommandOutput?.Success == true, secretsCommandOutput?.Stdout ?? "");
      string? passkeyHost = environment(AspireDeployParameters.ParameterEnvironmentVariable(AspireDeployParameters.PasskeyRpHostParameter))
        ?? aspireEnvironment.GetValueOrDefault(AspireDeployParameters.ParameterEnvironmentVariable(AspireDeployParameters.PasskeyRpHostParameter));
      string Setting(string parameter) => environment(AspireDeployParameters.ParameterEnvironmentVariable(parameter))
        ?? aspireEnvironment.GetValueOrDefault(AspireDeployParameters.ParameterEnvironmentVariable(parameter)) ?? "";
      string? passkeyProblem = DeployPipeline.PasskeyHostProblem(passkeyHost,
        Setting(AspireDeployParameters.PasskeyRpIdParameter), Setting(AspireDeployParameters.PasskeyOriginsParameter));
      if (passkeyProblem is not null)
      {
        return FailReport(terminal, verb, [passkeyProblem]);
      }

      if (customHost is not null)
      {
        try
        {
          customHosts = TimeWarp.Architecture.Aspire.AcaHost.CustomHosts(customHost, Setting(AspireDeployParameters.PasskeyOriginsParameter));
        }
        catch (ArgumentException argumentException)
        {
          return FailReport(terminal, verb, [argumentException.Message]);
        }
      }

      string? entraProblem = AspireDeployParameters.EntraCredentialProblem(
        appHostProject, environment, secretsFailure, secretsCommandOutput?.Stdout ?? "", ReadAppSettings(appHostProject));
      if (entraProblem is not null)
      {
        return FailReport(terminal, verb, [entraProblem]);
      }

      if (deployTarget == AspireDeploy.ContainerAppsNeonDeployTarget)
      {
        string? pooled = resolvedSecrets.FirstOrDefault(secretResolvedDeployParameter =>
          string.Equals(secretResolvedDeployParameter.Name, AspireDeploySecrets.NeonPooledConnectionStringParameter, StringComparison.Ordinal))?.Value;
        string? location = environment(AspireDeployAzure.AzureLocationVariable)
          ?? aspireEnvironment.GetValueOrDefault(AspireDeployAzure.AzureLocationVariable);
        string? warning = NeonConnection.RegionDistanceWarning(pooled, location);
        if (warning is not null)
        {
          terminal.WriteLine(warning.Yellow());
        }
      }
    }

    return new DeployPreflight(
      repoRoot, appHostProject, deployTarget, detail, aspireEnvironment, deployParameterResolution.Resolved, kubectlContext, azureSubscriptionId, resolvedSecrets, customHost, customHosts);
  }

  private static async Task<ClusterProbeResults> ProbeClusterAsync(
    string context, DeployParameterResolution deployParameterResolution, bool deploying, CancellationToken cancellationToken)
  {
    CommandOutput? reachCommandOutput = await ProbeAsync("kubectl", AspireDeployCluster.BuildKubectlReachabilityArguments(context), cancellationToken);
    string reachError = reachCommandOutput switch
    {
      null => "kubectl is not on PATH",
      { TimedOut: true } => $"timed out after {AspireDeployCluster.ProbeTimeout.TotalSeconds:0}s",
      _ => reachCommandOutput.Stderr,
    };
    ClusterProbeResults clusterProbeResults = new(context, reachCommandOutput?.Success == true, reachError);

    if (AspireDeployCluster.KindClusterName(context) is not null)
    {
      CommandOutput? kindCommandOutput = await ProbeAsync("kind", AspireDeployCluster.BuildKindClustersArguments(), cancellationToken);
      clusterProbeResults = clusterProbeResults with { KindProbeSucceeded = kindCommandOutput?.Success == true, KindTimedOut = kindCommandOutput?.TimedOut == true, KindOutput = kindCommandOutput?.Stdout ?? "" };
    }

    string? registry = AspireDeployCluster.RegistryToProbe(context, deployParameterResolution, deploying);
    if (registry is not null)
    {
      (bool answered, string? failure) = await RegistryAnswersAsync(registry, cancellationToken);
      clusterProbeResults = clusterProbeResults with { RegistryEndpoint = registry, RegistryAnswered = answered, RegistryFailure = failure };
    }

    return clusterProbeResults;
  }

  private static async Task<(bool Answered, string? Failure)> RegistryAnswersAsync(string endpoint, CancellationToken cancellationToken)
  {
    Uri? uri = AspireDeployCluster.BuildRegistryProbeUri(endpoint);
    if (uri is null)
    {
      return (false, "not a host:port or http(s) URL");
    }

    using System.Net.Http.HttpClient httpClient = new() { Timeout = TimeSpan.FromSeconds(5) };
    try
    {
      using System.Net.Http.HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(uri, cancellationToken);
      return (true, null);
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      return (false, $"no answer from {uri} within {httpClient.Timeout.TotalSeconds:0}s");
    }
    catch (System.Net.Http.HttpRequestException httpRequestException) when (!cancellationToken.IsCancellationRequested)
    {
      return (false, httpRequestException.InnerException is null ? httpRequestException.Message : $"{httpRequestException.Message} {httpRequestException.InnerException.Message}");
    }
  }

  internal static async Task<string?> ReadUserSecretAsync(string appHostProject, string key, CancellationToken cancellationToken)
  {
    CommandOutput? secretsCommandOutput = await ProbeAsync("dotnet", AspireDeployParameters.BuildUserSecretsListArguments(appHostProject), cancellationToken);
    return AspireDeployParameters.ParseUserSecret(secretsCommandOutput?.Success == true, secretsCommandOutput?.Stdout ?? "", key);
  }

  internal static async Task<ResolvedDeployParameter?> ResolveParameterAsync(string appHostProject, string name, CancellationToken cancellationToken)
  {
    CommandOutput? secretsCommandOutput = await ProbeAsync("dotnet", AspireDeployParameters.BuildUserSecretsListArguments(appHostProject), cancellationToken);
    DeployParameterResolution deployParameterResolution = AspireDeployParameters.ResolveParameters(
      [name], AspireDeployParameters.CaseInsensitiveEnvironment(EnvironmentVariables()), secretsCommandOutput?.Success == true, secretsCommandOutput?.Stdout ?? "",
      ReadAppSettings(appHostProject));
    return deployParameterResolution.Resolved.Count > 0 ? deployParameterResolution.Resolved[0] : null;
  }

  private static Dictionary<string, string> EnvironmentVariables()
  {
    Dictionary<string, string> variables = new(StringComparer.Ordinal);
    foreach (System.Collections.DictionaryEntry dictionaryEntry in Environment.GetEnvironmentVariables())
    {
      if (dictionaryEntry.Key is string name && dictionaryEntry.Value is string value)
      {
        variables[name] = value;
      }
    }

    return variables;
  }

  private static DeployPreflight? FailReport(ITerminal terminal, string verb, IReadOnlyList<string> problems)
  {
    foreach (string line in AspireDeployText.BuildPreflightReport(verb, problems))
    {
      terminal.WriteErrorLine(line.Red());
    }

    Environment.ExitCode = 1;
    return null;
  }

  internal static async Task<CommandOutput?> ProbeAsync(string executable, string[] arguments, CancellationToken cancellationToken) =>
    PathResolver.ResolveExecutable(executable) is null
      ? null
      : await Shell.Builder(executable)
        .WithArguments(arguments)
        .WithTimeout(AspireDeployCluster.ProbeTimeout)
        .WithNoValidation()
        .CaptureAsync(cancellationToken);

  private static AppSettingsFile[] ReadAppSettings(string appHostProject)
  {
    string directory = Path.GetDirectoryName(appHostProject)!;
    return
    [
      .. AspireDeployParameters.AppSettingsFileNames()
        .Select(fileName => (FileName: fileName, Path: Path.Combine(directory, fileName)))
        .Where(file => File.Exists(file.Path))
        .Select(file => new AppSettingsFile(file.FileName, File.ReadAllText(file.Path))),
    ];
  }

  private static DeployPreflight? Fail(ITerminal terminal, string message)
  {
    terminal.WriteErrorLine(message.Red());
    Environment.ExitCode = 1;
    return null;
  }
}
