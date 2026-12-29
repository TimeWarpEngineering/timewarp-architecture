#region Purpose
// Copies AppHost user secrets into the aspire process environment for `dev deploy`.
#endregion

#region Design
// Aspire reads its configuration from the environment, then (Development only) the AppHost user secrets.
// `aspire deploy --environment Production` does not load user secrets, so the values the operator keeps there
// are copied into the child process as Azure__* and Parameters__* variables. A variable already in the
// environment is inherited and left alone. Azure:Location and Azure:ResourceGroup user secrets are copied to
// Azure__Location and Azure__ResourceGroup when those variables are unset; otherwise Aspire prompts.
//
// A secret deploy value (a password, a client secret, a Neon connection string) is copied into the aspire
// process environment as Parameters__<name> (AddSecretParameterEnvironment). The plan and argv never contain it.
// Every deploy target copies the passkey host and four Entra parameters from user secrets when unset.
// PublishEnvironment passes the same set to aspire publish without exposing deploy-only secrets.
#endregion

namespace DevCli.Services;

internal static class AspireDeployEnvironment
{
  internal static void AddSecretParameterEnvironment(
    IDictionary<string, string> aspireEnvironment,
    IReadOnlyList<ResolvedDeployParameter> secrets,
    Func<string, string?> environment)
  {
    foreach (ResolvedDeployParameter secretResolvedDeployParameter in secrets)
    {
      CopyWhenUnset(aspireEnvironment, environment, AspireDeployParameters.ParameterEnvironmentVariable(secretResolvedDeployParameter.Name), secretResolvedDeployParameter.Value);
    }
  }

  private static readonly string[] PublishParameters =
  [
    AspireDeployParameters.PasskeyRpIdParameter, AspireDeployParameters.PasskeyOriginsParameter,
    AspireDeployParameters.PasskeyRpHostParameter, AspireDeployParameters.EntraClientIdParameter,
    AspireDeployParameters.EntraTenantIdParameter, AspireDeployParameters.EntraPublicOriginParameter,
    AspireDeployParameters.EntraClientSecretParameter,
  ];

  internal static void CopyPublishParametersWhenUnset(
    IDictionary<string, string> aspireEnvironment,
    Func<string, string?> environment,
    bool userSecretsProbeSucceeded,
    string userSecretsOutput)
  {
    foreach (string name in PublishParameters)
    {
      CopyUserSecretWhenUnset(
        aspireEnvironment, environment, userSecretsProbeSucceeded, userSecretsOutput,
        AspireDeployParameters.ParameterEnvironmentVariable(name), AspireDeployParameters.ParameterConfigurationKey(name));
    }
  }

  internal static Dictionary<string, string> PublishEnvironment(IReadOnlyDictionary<string, string> aspireEnvironment)
  {
    Dictionary<string, string> publishEnvironment = [];
    foreach (string name in PublishParameters)
    {
      string variable = AspireDeployParameters.ParameterEnvironmentVariable(name);
      if (aspireEnvironment.TryGetValue(variable, out string? value))
      {
        publishEnvironment[variable] = value;
      }
    }

    return publishEnvironment;
  }

  internal static void AddAzureUserSecretEnvironment(
    IDictionary<string, string> aspireEnvironment,
    Func<string, string?> environment,
    bool userSecretsProbeSucceeded,
    string userSecretsOutput)
  {
    CopyUserSecretWhenUnset(aspireEnvironment, environment, userSecretsProbeSucceeded, userSecretsOutput, AspireDeployAzure.AzureLocationVariable, AspireDeployAzure.AzureLocationConfigurationKey);
    CopyUserSecretWhenUnset(aspireEnvironment, environment, userSecretsProbeSucceeded, userSecretsOutput, AspireDeployAzure.AzureResourceGroupVariable, AspireDeployAzure.AzureResourceGroupConfigurationKey);
  }

  private static void CopyUserSecretWhenUnset(
    IDictionary<string, string> aspireEnvironment,
    Func<string, string?> environment,
    bool userSecretsProbeSucceeded,
    string userSecretsOutput,
    string variable,
    string configurationKey)
  {
    string? value = AspireDeployParameters.ParseUserSecret(userSecretsProbeSucceeded, userSecretsOutput, configurationKey);
    if (value is not null)
    {
      CopyWhenUnset(aspireEnvironment, environment, variable, value);
    }
  }

  private static void CopyWhenUnset(
    IDictionary<string, string> aspireEnvironment, Func<string, string?> environment, string variable, string value)
  {
    if (string.IsNullOrWhiteSpace(environment(variable)))
    {
      aspireEnvironment[variable] = value;
    }
  }
}
