#region Purpose
// Resolves the AppHost deploy parameters for `dev deploy` / `dev deprovision` / `dev open` /
// `dev deploy migrate`: environment, user secret, then appsettings, plus the refusals for unset ones.
#endregion

#region Design
// Deploy parameters (tasks 286, 288): the AppHost declares per-deployment parameters with no value in
// code (for kubernetes: k8s-namespace, helm-release-name, registry-endpoint, registry-repository) and
// reads them from configuration as Parameters:<name>. None of them is a secret. Three are the app's
// identity — k8s-namespace, helm-release-name and registry-repository — and are committed in the
// AppHost appsettings.json Parameters section, set to the app's kebab name by the template
// (.template.config appNameKebab); registry-endpoint is committed as localhost:5001, the kind
// recipe's registry, and an AKS operator overrides it per machine. `dev deploy` resolves every
// required parameter of the target in the order Aspire's configuration applies it: a
// Parameters__<name> environment variable, then the AppHost user secret Parameters:<name> (read by
// wrapping `dotnet user-secrets list`), then appsettings.Production.json (DeployEnvironment — the
// template ships none) and appsettings.json beside the AppHost project, read as plain JSON (the
// Parameters section, keys matched case-insensitively), so the plan's "from …" label names the
// source Aspire will use. It refuses with one report listing each parameter still missing and the
// exact command to set it, and forwards the resolved values as `--Parameters:<name>=<value>` after
// `--`, so Aspire never reaches a parameter prompt it cannot show. The required lists are the
// AppHost's value-less parameters per target; a parameter with a default in code is not listed.
//
// The environment variable is matched case-insensitively, like .NET configuration matches keys. When `dotnet user-secrets
// list` itself fails and a parameter is missing, the report says the secrets could not be read (with
// the timeout or exit code). Command output can contain secrets. An unresolved Entra client id
// after a failed read leaves sign-in status unknown, so deploy stops before confirmation.
//
// Forwarded parameters must be non-secret: the plan prints each value and it is visible in the aspire
// process's argv. A secret deploy value (a password, a client secret) stays in the AppHost user secrets
// or a Parameters__<name> environment variable. Never add one to RequiredParameters, and never commit
// one to appsettings.json. Deploy runs as Production, so a secret resolved from user secrets is copied
// into the aspire process environment as Parameters__<name> (AddSecretParameterEnvironment). A value
// already in the environment is left alone. The plan and argv never contain it.
//
// `dev deprovision` resolves the same parameters best-effort and forwards those that are set, so
// `aspire destroy` sees the deployment's configuration if its pipeline resolves parameters; it never
// refuses on a missing one (destroy works from Aspire's recorded deployment state) and never probes
// the registry.
// ParseAppSettingsParameter treats objects, arrays, and null as absent.
// FindProperty keeps the last case-insensitive match, as the JSON provider does.
#endregion

namespace DevCli.Services;

internal static class AspireDeployParameters
{
  internal const string HelmReleaseNameParameter = "helm-release-name";
  internal const string KubernetesNamespaceParameter = "k8s-namespace";
  internal const string RegistryEndpointParameter = "registry-endpoint";
  internal const string RegistryRepositoryParameter = "registry-repository";
  internal const string UserSecretSource = "AppHost user secret";
  internal const string AppSettingsFileName = "appsettings.json";
  internal const string ParametersSection = "Parameters";
  internal const string EntraClientIdParameter = "entra-client-id";
  internal const string EntraTenantIdParameter = "entra-tenant-id";
  internal const string EntraPublicOriginParameter = "entra-public-origin";
  internal const string EntraClientSecretParameter = "entra-client-secret";

  internal const string PasskeyRpIdParameter = "passkey-rp-id";
  internal const string PasskeyOriginsParameter = "passkey-origins";
  internal const string PasskeyRpHostParameter = "passkey-rp-host";

  internal static string[] RequiredParameters(DeployTarget deployTarget) =>
    deployTarget == AspireDeploy.KubernetesDeployTarget
      ? [KubernetesNamespaceParameter, HelmReleaseNameParameter, RegistryEndpointParameter, RegistryRepositoryParameter]
      : [];

  internal static string ParameterConfigurationKey(string name) => $"Parameters:{name}";

  internal static string ParameterEnvironmentVariable(string name) => $"Parameters__{name}";

  internal static Func<string, string?> CaseInsensitiveEnvironment(IReadOnlyDictionary<string, string> variables) =>
    name => variables.TryGetValue(name, out string? exact)
      ? exact
      : variables.FirstOrDefault(keyValuePair => string.Equals(keyValuePair.Key, name, StringComparison.OrdinalIgnoreCase)).Value;

  internal static string[] AppSettingsFileNames() => [$"appsettings.{AspireDeploy.DeployEnvironment}.json", AppSettingsFileName];

  internal static string AppSettingsSource(string fileName) => $"AppHost {fileName}";

  internal static string? ParseAppSettingsParameter(string json, string name)
  {
    try
    {
      using var jsonDocument = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
      if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object
        || FindProperty(jsonDocument.RootElement, ParametersSection) is not { ValueKind: JsonValueKind.Object } section
        || FindProperty(section, name) is not { } value)
      {
        return null;
      }

      string? text = value.ValueKind switch
      {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.GetRawText(),
        JsonValueKind.Undefined or JsonValueKind.Object or JsonValueKind.Array or JsonValueKind.Null => null,
        _ => null,
      };
      return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private static JsonElement? FindProperty(JsonElement element, string name)
  {
    JsonElement? found = null;
    foreach (JsonProperty jsonProperty in element.EnumerateObject())
    {
      if (string.Equals(jsonProperty.Name, name, StringComparison.OrdinalIgnoreCase))
      {
        found = jsonProperty.Value;
      }
    }

    return found;
  }

  internal static DeployParameterResolution ResolveParameters(
    DeployTarget deployTarget,
    Func<string, string?> environment,
    bool userSecretsProbeSucceeded,
    string userSecretsOutput,
    IReadOnlyList<AppSettingsFile>? appSettings = null) =>
    ResolveParameters(RequiredParameters(deployTarget), environment, userSecretsProbeSucceeded, userSecretsOutput, appSettings);

  internal static DeployParameterResolution ResolveParameters(
    IReadOnlyList<string> names,
    Func<string, string?> environment,
    bool userSecretsProbeSucceeded,
    string userSecretsOutput,
    IReadOnlyList<AppSettingsFile>? appSettings = null)
  {
    List<ResolvedDeployParameter> resolved = [];
    List<string> missing = [];
    foreach (string name in names)
    {
      string? fromEnvironment = environment(ParameterEnvironmentVariable(name));
      string? fromSecret = ParseUserSecret(userSecretsProbeSucceeded, userSecretsOutput, ParameterConfigurationKey(name));
      if (!string.IsNullOrWhiteSpace(fromEnvironment))
      {
        resolved.Add(new ResolvedDeployParameter(name, fromEnvironment.Trim(), $"{ParameterEnvironmentVariable(name)} environment variable"));
      }
      else if (fromSecret is not null)
      {
        resolved.Add(new ResolvedDeployParameter(name, fromSecret, UserSecretSource));
      }
      else if ((appSettings ?? [])
        .Select(appSettingsFile => (appSettingsFile.FileName, Value: ParseAppSettingsParameter(appSettingsFile.Json, name)))
        .FirstOrDefault(candidate => candidate.Value is not null) is { Value: { } fromAppSettings } candidate)
      {
        resolved.Add(new ResolvedDeployParameter(name, fromAppSettings, AppSettingsSource(candidate.FileName)));
      }
      else
      {
        missing.Add(name);
      }
    }

    return new DeployParameterResolution(resolved, missing);
  }

  internal static string? EntraCredentialProblem(
    string appHostProject, Func<string, string?> environment, string? userSecretsFailure,
    string userSecretsOutput, IReadOnlyList<AppSettingsFile> appSettings)
  {
    DeployParameterResolution deployParameterResolution = ResolveParameters(
      [EntraClientIdParameter, EntraClientSecretParameter], environment, userSecretsFailure is null, userSecretsOutput, appSettings);
    if (deployParameterResolution.Missing.Contains(EntraClientIdParameter))
    {
      return userSecretsFailure is null
        ? null
        : $"{UserSecretsUnreadableMessage(appHostProject, userSecretsFailure)} Cannot determine whether Microsoft 365 sign-in is enabled. Check {ParameterEnvironmentVariable(EntraClientIdParameter)} and {ParameterEnvironmentVariable(EntraClientSecretParameter)}.";
    }

    string? secret = deployParameterResolution.Resolved.FirstOrDefault(resolvedDeployParameter => resolvedDeployParameter.Name == EntraClientSecretParameter)?.Value;
    if (secret is not null && !string.Equals(secret, "unused", StringComparison.OrdinalIgnoreCase))
    {
      return null;
    }

    string problem = $"Microsoft 365 sign-in requires a real secret. Set {ParameterEnvironmentVariable(EntraClientSecretParameter)} "
      + $"or run dotnet user-secrets set '{ParameterConfigurationKey(EntraClientSecretParameter)}' '<value>' --project '{appHostProject}'.";
    return userSecretsFailure is null ? problem : $"{UserSecretsUnreadableMessage(appHostProject, userSecretsFailure)} {problem}";
  }

  internal static string[] BuildMissingParameterLines(string appHostProject, DeployTarget deployTarget, IReadOnlyList<string> missing) =>
  [
    $"Missing deploy parameter{(missing.Count == 1 ? "" : "s")} for {deployTarget.Name}: {string.Join(", ", missing)}. "
      + $"Commit each in the {ParametersSection} section of the AppHost {AppSettingsFileName} when every machine shares it, or set it per machine in the AppHost user secrets:",
    .. missing.Select(name => $"  dotnet user-secrets set '{ParameterConfigurationKey(name)}' '<value>' --project '{appHostProject}'"),
    "or for the current pwsh session only:",
    .. missing.Select(name => $"  ${{env:{ParameterEnvironmentVariable(name)}}} = '<value>'"),
  ];

  internal static string[] CollectParameterProblems(
    string appHostProject, DeployTarget deployTarget, DeployParameterResolution deployParameterResolution, string? userSecretsFailure) =>
    deployParameterResolution.Missing.Count == 0
      ? []
      :
      [
        .. userSecretsFailure is null ? (string[])[] : [UserSecretsUnreadableMessage(appHostProject, userSecretsFailure)],
        string.Join('\n', BuildMissingParameterLines(appHostProject, deployTarget, deployParameterResolution.Missing)),
      ];

  internal static string UserSecretsUnreadableMessage(string appHostProject, string reason) =>
    $"Could not read the AppHost user secrets (`dotnet user-secrets list --project '{appHostProject}'` failed: {reason}), "
    + "so parameters set there are not visible. Fix that first (e.g. `dotnet restore` the AppHost); the settings below may already be set.";

  internal static string[] BuildUserSecretsListArguments(string appHostProject) =>
    ["user-secrets", "list", "--project", appHostProject];

  internal static string? ParseUserSecret(bool probeSucceeded, string output, string key)
  {
    if (!probeSucceeded)
    {
      return null;
    }

    foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
      int separator = line.IndexOf(" = ", StringComparison.Ordinal);
      if (separator > 0 && string.Equals(line[..separator].Trim(), key, StringComparison.OrdinalIgnoreCase))
      {
        string value = line[(separator + 3)..].Trim();
        return value.Length > 0 ? value : null;
      }
    }

    return null;
  }

  internal static string[] BuildParameterLines(IReadOnlyList<ResolvedDeployParameter> parameters) =>
    [.. parameters.Select(resolvedDeployParameter => $"  Parameter:   {resolvedDeployParameter.Name}={resolvedDeployParameter.Value} (from the {resolvedDeployParameter.Source})")];
}
