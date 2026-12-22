#region Purpose
// Resolves the secret deploy parameters (aca-neon's Neon connection strings) and words the
// refusals for missing or committed ones.
#endregion

#region Design
// aca-neon (task 317) is an Azure Container Apps target with no Flexible Server. Its two Neon
// connection strings are SecretParameters: resolved from the environment or AppHost user secrets,
// refused when a copy is in appsettings, and checked for shape. dev deploy resolves both and copies
// them into the aspire environment as AspireDeployEnvironment does. dev deploy migrate resolves and shape-checks only the
// direct string and does not probe az login. Neither value is printed or placed on argv.
// Destroying the resource group does not delete the Neon project and there is no Key Vault to purge.
//
// A secret is never printed, never placed on argv and never suggested for appsettings.json; the refusals here
// name the parameter, not its value.
#endregion

namespace DevCli.Services;

internal static class AspireDeploySecrets
{
  internal const string NeonPooledConnectionStringParameter = "neon-pooled-connection-string";
  internal const string NeonDirectConnectionStringParameter = "neon-direct-connection-string";

  internal static string[] SecretParameters(DeployTarget deployTarget) =>
    SecretParameters(deployTarget, PreflightScope.DeployPreflightScope);

  internal static string[] SecretParameters(DeployTarget deployTarget, PreflightScope preflightScope)
  {
    if (deployTarget != AspireDeploy.ContainerAppsNeonDeployTarget)
    {
      return [];
    }

    return preflightScope == PreflightScope.MigratePreflightScope
      ? [NeonDirectConnectionStringParameter]
      : [NeonPooledConnectionStringParameter, NeonDirectConnectionStringParameter];
  }

  internal static SecretResolution ResolveSecrets(
    IReadOnlyList<string> names,
    Func<string, string?> environment,
    bool userSecretsProbeSucceeded,
    string userSecretsOutput,
    IReadOnlyList<AppSettingsFile>? appSettings = null)
  {
    List<ResolvedDeployParameter> resolved = [];
    List<string> missing = [];
    List<string> committed = [];
    foreach (string name in names)
    {
      string? fromAppSettings = (appSettings ?? [])
        .Select(appSettingsFile => AspireDeployParameters.ParseAppSettingsParameter(appSettingsFile.Json, name))
        .FirstOrDefault(value => value is not null);
      if (fromAppSettings is not null)
      {
        committed.Add(name);
      }

      string? fromEnvironment = environment(AspireDeployParameters.ParameterEnvironmentVariable(name));
      string? fromSecret = AspireDeployParameters.ParseUserSecret(userSecretsProbeSucceeded, userSecretsOutput, AspireDeployParameters.ParameterConfigurationKey(name));
      if (!string.IsNullOrWhiteSpace(fromEnvironment))
      {
        resolved.Add(new ResolvedDeployParameter(name, fromEnvironment.Trim(), $"{AspireDeployParameters.ParameterEnvironmentVariable(name)} environment variable"));
      }
      else if (fromSecret is not null)
      {
        resolved.Add(new ResolvedDeployParameter(name, fromSecret, AspireDeployParameters.UserSecretSource));
      }
      else if (fromAppSettings is null)
      {
        missing.Add(name);
      }
    }

    return new SecretResolution(resolved, missing, committed);
  }

  internal static string[] CollectSecretProblems(
    string appHostProject, DeployTarget deployTarget, SecretResolution secretResolution, string? userSecretsFailure)
  {
    List<string> lines = [];
    if (userSecretsFailure is not null && secretResolution.Missing.Count > 0)
    {
      lines.Add(AspireDeployParameters.UserSecretsUnreadableMessage(appHostProject, userSecretsFailure));
    }

    foreach (string name in secretResolution.CommittedToAppSettings)
    {
      lines.Add(
        $"Neon connection string '{name}' is in the AppHost appsettings. Remove it and set it with user secrets; a connection string must never be committed.");
    }

    if (secretResolution.Missing.Count > 0)
    {
      lines.Add(
        $"Missing Neon connection string{(secretResolution.Missing.Count == 1 ? "" : "s")} for {deployTarget.Name}: {string.Join(", ", secretResolution.Missing)}. "
        + "Set each in the AppHost user secrets or a Parameters__ environment variable. Do not commit them in appsettings.json.");
      foreach (string name in secretResolution.Missing)
      {
        lines.Add($"  dotnet user-secrets set '{AspireDeployParameters.ParameterConfigurationKey(name)}' '<value>' --project '{appHostProject}'");
      }
    }

    return [.. lines];
  }
}
