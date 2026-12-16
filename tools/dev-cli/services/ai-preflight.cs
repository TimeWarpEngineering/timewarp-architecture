#region Purpose
// Decides whether `dev run` should warn that the host chat target (AI:Endpoint, AI:Model, AI:ApiKey) is incomplete. Never prints the key.
#endregion

#region Design
// dev-cli does not reference web-server. The key names, the project path and the user-secrets id
// duplicate AiChatDefaults (source/container-apps/web/features/agent-chat/ai-chat-contracts.cs).
// A value in the environment (AI__Endpoint, AI__Model, AI__ApiKey) or in `dotnet user-secrets list`
// output counts. That list prints `Key = Value` (spaces around the separator), the same shape
// AspireDeployParameters.ParseUserSecret reads. The value is never returned.
// SetupCommand must stay identical to AiChatDefaults.SetupCommand.
// UserSecretsId is web-server's user-secrets id, so --id works from any directory. Generation
// replaces it with the app's own, as in the csproj (template.json guids, task 622).
// A complete target is all three keys non-whitespace. A partial target names the missing keys.
// With AI:ApiKey set and AI:Endpoint or AI:Model missing, web-server fails ValidateOnStart, so the
// lead says web-server will not start (KeyWithoutTargetLead). Without the key the host target is
// only unset and Ask shows the setup command.
// SetupCommand_Should_AppearInTheContractsSource in dev-cli-tests checks the example endpoint and
// model against AiChatDefaults.DefaultEndpoint and DefaultModel.
#endregion

namespace DevCli.Services;

internal static class AiPreflight
{
  internal const string ApiKeyName = "AI:ApiKey";

  internal const string EndpointName = "AI:Endpoint";

  internal const string ModelName = "AI:Model";

  internal const string ApiKeyEnvironmentVariable = "AI__ApiKey";

  internal const string EndpointEnvironmentVariable = "AI__Endpoint";

  internal const string ModelEnvironmentVariable = "AI__Model";

  internal const string EnvironmentVariable = ApiKeyEnvironmentVariable;

  internal const string WebServerProject =
    "source/container-apps/web/projects/web-server/web-server.csproj";

  internal const string UserSecretsId = "0e53fdd3-6f93-4d5a-9c86-040621f7929e";

  internal const string SetupCommand =
    "dotnet user-secrets set \"AI:Endpoint\" \"https://api.x.ai/v1\" --id " + UserSecretsId
    + "\n"
    + "dotnet user-secrets set \"AI:Model\" \"grok-4.7\" --id " + UserSecretsId
    + "\n"
    + "dotnet user-secrets set \"AI:ApiKey\" \"<your-api-key>\" --id " + UserSecretsId;

  internal const string MissingKeyLead =
    "Warning: AI:Endpoint, AI:Model, and AI:ApiKey are not all set. Ctrl-K Ask will show this command:";

  internal const string UnreadableSecretsLead =
    "Warning: could not read web-server user secrets, so the host chat target is treated as unset. Ctrl-K Ask will show this command:";

  internal static bool HasKey(string? environmentValue, string? secretsList) =>
    HasNamedValue(ApiKeyName, environmentValue, secretsList);

  internal static bool IsComplete(
    string? endpointEnvironmentValue,
    string? modelEnvironmentValue,
    string? apiKeyEnvironmentValue,
    string? secretsList) =>
    HasNamedValue(EndpointName, endpointEnvironmentValue, secretsList)
    && HasNamedValue(ModelName, modelEnvironmentValue, secretsList)
    && HasNamedValue(ApiKeyName, apiKeyEnvironmentValue, secretsList);

  internal static IReadOnlyList<string> MissingNames(
    string? endpointEnvironmentValue,
    string? modelEnvironmentValue,
    string? apiKeyEnvironmentValue,
    string? secretsList)
  {
    List<string> missing = [];
    if (!HasNamedValue(EndpointName, endpointEnvironmentValue, secretsList))
    {
      missing.Add(EndpointName);
    }

    if (!HasNamedValue(ModelName, modelEnvironmentValue, secretsList))
    {
      missing.Add(ModelName);
    }

    if (!HasNamedValue(ApiKeyName, apiKeyEnvironmentValue, secretsList))
    {
      missing.Add(ApiKeyName);
    }

    return missing;
  }

  internal static string WarningLead(bool secretsListSucceeded, IReadOnlyList<string>? missingNames = null)
  {
    if (!secretsListSucceeded)
    {
      return UnreadableSecretsLead;
    }

    if (missingNames is { Count: > 0 } && !missingNames.Contains(ApiKeyName))
    {
      return KeyWithoutTargetLead(missingNames);
    }

    if (missingNames is { Count: > 0 } && missingNames.Count < 3)
    {
      return "Warning: host chat target is incomplete. Missing "
        + string.Join(" and ", missingNames)
        + ". Ctrl-K Ask will show this command:";
    }

    return MissingKeyLead;
  }

  internal static string KeyWithoutTargetLead(IReadOnlyList<string> missingNames) =>
    "Warning: AI:ApiKey is set but "
    + string.Join(" and ", missingNames)
    + (missingNames.Count == 1 ? " is" : " are")
    + " missing. web-server will not start until "
    + (missingNames.Count == 1 ? "it is" : "they are")
    + " set:";

  private static bool HasNamedValue(string keyName, string? environmentValue, string? secretsList) =>
    !string.IsNullOrWhiteSpace(environmentValue) || HasSecret(secretsList, keyName);

  private static bool HasSecret(string? secretsList, string keyName)
  {
    if (string.IsNullOrWhiteSpace(secretsList))
    {
      return false;
    }

    foreach (string line in secretsList.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
      int separator = line.IndexOf(" = ", StringComparison.Ordinal);
      if (separator <= 0)
      {
        continue;
      }

      if (!string.Equals(line[..separator].Trim(), keyName, StringComparison.OrdinalIgnoreCase))
      {
        continue;
      }

      return line[(separator + 3)..].Trim().Length > 0;
    }

    return false;
  }
}
