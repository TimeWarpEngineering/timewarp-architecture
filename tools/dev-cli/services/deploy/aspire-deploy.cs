#region Purpose
// Deploy targets and the `aspire deploy` / `aspire destroy` argument builders for `dev deploy` /
// `dev deprovision` (manual `aspire deploy` / `aspire destroy` per publish target).
#endregion

#region Design
// Pure helpers (no Amuru/Terminal) so tests/tools/dev-cli-tests can Compile-include them and gate
// both verbs without deploying anything. The process half (the aspire/helm/kubectl/az probes) lives in
// services/aspire-deploy-preflight.cs.
//
// The former single AspireDeploy class is split by responsibility, all in services/deploy/:
// AspireDeploy (targets, deploy/destroy arguments), AspireDeployParameters, AspireDeploySecrets,
// AspireDeployCluster, AspireDeployAzure, AspireDeployEnvironment and AspireDeployText.
//
// Deploying is a deliberate action (task 070-006), never a side effect of a merge. An operator runs these
// verbs; the one CI caller is the app workflow's deploy job, which runs `dev deploy` on a published release
// or a manual dispatch (task 529). No `dev workflow` mode calls them. The target is the AppHost's Publish:Target switch (publish-target.cs), passed through
// as `-- --Publish:Target=<name>` exactly like `dev publish`; the default is the AppHost's default
// (compose).
//
// Destroying is Aspire's: `dev deprovision` runs `aspire destroy` and trusts it. `aspire destroy`
// only knows deployments `aspire deploy` recorded on THIS machine, so on failure the verb prints the
// manual removal for the target (BuildManualCleanupLines) and exits with Aspire's exit code. The dev
// CLI never inspects Aspire's own deployment state and never runs the manual removal itself.
//
// Runtime neutrality (task 277): nothing here calls a container CLI. Compose deploy and destroy are
// Aspire's, which honour ASPIRE_CONTAINER_RUNTIME; the runtime name only appears in printed text.
#endregion

namespace DevCli.Services;

internal static class AspireDeploy
{
  internal static readonly Version MinimumCliVersion = new(17, 0);

  internal const string DeployEnvironment = "Production";
  internal const string ContainerRuntimeVariable = "ASPIRE_CONTAINER_RUNTIME";
  internal const string DefaultContainerRuntime = "docker";
  internal const string PostgresClaimName = "postgres-data";
  internal const string PostgresKeyVaultTag = "postgres-kv";

  internal static readonly DeployTarget ComposeDeployTarget = new("compose");
  internal static readonly DeployTarget KubernetesDeployTarget = new("kubernetes");
  internal static readonly DeployTarget ContainerAppsDeployTarget = new("aca");
  internal static readonly DeployTarget ContainerAppsNeonDeployTarget = new("aca-neon");

  internal static readonly DeployTarget[] Targets = [ComposeDeployTarget, KubernetesDeployTarget, ContainerAppsDeployTarget, ContainerAppsNeonDeployTarget];

  internal static bool IsAzureContainerApps(DeployTarget deployTarget) => deployTarget == ContainerAppsDeployTarget || deployTarget == ContainerAppsNeonDeployTarget;

  internal static bool ServesThroughIngress(string? targetName) =>
    ResolveTarget(targetName) is { } deployTarget && !IsAzureContainerApps(deployTarget);

  internal static bool UsesFlexibleServer(DeployTarget deployTarget) => deployTarget == ContainerAppsDeployTarget;

  internal static bool UsesMigrationBundle(DeployTarget deployTarget) => IsAzureContainerApps(deployTarget);

  internal static DeployTarget DefaultDeployTarget => ComposeDeployTarget;

  internal static DeployTarget? ResolveTarget(string? name) =>
    string.IsNullOrWhiteSpace(name)
      ? DefaultDeployTarget
      : Targets.FirstOrDefault(deployTarget => string.Equals(deployTarget.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

  internal static string UnknownTargetMessage(string name) =>
    $"Unknown deploy target '{name}'. Valid targets: {string.Join(", ", Targets.Select(deployTarget => deployTarget.Name))} (default: {DefaultDeployTarget.Name}).";

  internal static string[] BuildDeployArguments(string appHostProject, DeployTarget deployTarget, bool nonInteractive, IReadOnlyList<ResolvedDeployParameter> parameters) =>
  [
    "deploy", "--apphost", appHostProject, "--environment", DeployEnvironment,
    .. nonInteractive ? (string[])["--non-interactive"] : [],
    "--", $"--Publish:Target={deployTarget.Name}",
    .. parameters.Select(resolvedDeployParameter => $"--{AspireDeployParameters.ParameterConfigurationKey(resolvedDeployParameter.Name)}={resolvedDeployParameter.Value}"),
  ];

  internal static string[] BuildDeployArguments(
    string appHostProject,
    DeployTarget deployTarget,
    bool nonInteractive,
    IReadOnlyList<ResolvedDeployParameter> parameters,
    IReadOnlyList<ResolvedDeployParameter> secrets)
  {
    RejectSecretsOnParameters(parameters, secrets);
    return BuildDeployArguments(appHostProject, deployTarget, nonInteractive, parameters);
  }

  internal static bool ProbesAzureAccount(DeployTarget deployTarget, PreflightScope preflightScope) =>
    IsAzureContainerApps(deployTarget) && !(deployTarget == ContainerAppsNeonDeployTarget && preflightScope == PreflightScope.MigratePreflightScope);

  internal static string[] BuildDestroyArguments(string appHostProject, DeployTarget deployTarget, bool yes, IReadOnlyList<ResolvedDeployParameter> parameters) =>
  [
    "destroy", "--apphost", appHostProject, "--environment", DeployEnvironment,
    .. yes ? (string[])["--yes", "--non-interactive"] : [],
    "--", $"--Publish:Target={deployTarget.Name}",
    .. parameters.Select(resolvedDeployParameter => $"--{AspireDeployParameters.ParameterConfigurationKey(resolvedDeployParameter.Name)}={resolvedDeployParameter.Value}"),
  ];

  internal static string ContainerRuntime(string? configured) =>
    string.IsNullOrWhiteSpace(configured) ? DefaultContainerRuntime : configured.Trim();

  internal static void RejectSecretsOnParameters(
    IReadOnlyList<ResolvedDeployParameter> parameters,
    IReadOnlyList<ResolvedDeployParameter> secrets)
  {
    foreach (ResolvedDeployParameter secretResolvedDeployParameter in secrets)
    {
      if (parameters.Any(resolvedDeployParameter => string.Equals(resolvedDeployParameter.Name, secretResolvedDeployParameter.Name, StringComparison.Ordinal)))
      {
        throw new InvalidOperationException(
          $"Secret parameter '{secretResolvedDeployParameter.Name}' is on the deploy parameter list. Secrets are copied as Parameters__ environment variables and are not forwarded.");
      }
    }
  }
}
