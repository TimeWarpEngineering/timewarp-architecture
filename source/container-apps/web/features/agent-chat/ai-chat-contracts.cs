#region Purpose
// Shared Ask chat constants: configuration keys, the default chat target, and the setup hint.
#endregion

#region Design
// The key names, the web-server project path and its user-secrets id are duplicated by dev-cli (it
// must not reference this assembly). Generation replaces the id with the app's own (template.json
// guids, task 622). DefaultEndpoint and DefaultModel are placeholders for site and
// user forms, and examples in the Development setup command. The host target does not fall back to
// them: AI:ApiKey, AI:Endpoint, and AI:Model are an atomic triplet. Checked
// https://docs.x.ai/docs/models on 2026-10-09: grok-4.7 is the current recommended chat and code
// model and the alias tracks the latest stable release.
// Any OpenAI-compatible chat-completions base URL works as the endpoint (task 454).
// AuthenticatedPolicy repeats IdentitySessionDefaults.AuthenticatedPolicy. Contracts cannot
// reference that server type. TWA0024 constant-folds the attribute against the server AddPolicy.
// The relay accepts identity-session and mock-identity-session only. Agent-token is omitted so
// an agent bearer cannot spend the chat API key.
// HostSetupText is the copy-paste command in Development and the AI__Endpoint / AI__Model /
// AI__ApiKey sentence everywhere else. Neither includes the Admin → AI sentence. That sentence is
// separate, and only when this host can store an admin key. DeployedSetupHint does not include the
// user-secrets id.
// ApiKeyKey: User-secrets and configuration key for the chat API key. Never written to appsettings.
// DeployedSetupHint: Shown outside Development. Names the three environment variables. Does not
// include the user-secrets id or AdminAiSentence.
// HostSetupText: The copy-paste command in Development, otherwise DeployedSetupHint. Does not include AdminAiSentence.
// AdminAiPath is the Admin → AI route the administrator's setup hint links to (task 635).
// AssistantOffProblemType is the Type of AgentChatProblems.AssistantOff, so the SPA recognizes
// the refusal without matching text. MemberNotAvailable is what a person without settings.write
// sees in Ask when no chat target resolves: no command, configuration key or user-secrets id.
// PrivacyNotice: Shown in Ask only when RecordChats is true. AI:PrivacyNotice overrides it.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class AiChatDefaults
{
  public const string SectionName = "AI";

  public const string ApiKeyKey = "AI:ApiKey";

  public const string ModelKey = "AI:Model";

  public const string EndpointKey = "AI:Endpoint";

  public const string DefaultModel = "grok-4.7";

  public const string DefaultEndpoint = "https://api.x.ai/v1";

  public const string AuthenticatedPolicy = "identity-session-authenticated";

  public const string ProjectPath = "source/container-apps/web/projects/web-server/web-server.csproj";

  public const string UserSecretsId = "0e53fdd3-6f93-4d5a-9c86-040621f7929e";

  public const string SetupCommand =
    "dotnet user-secrets set \"AI:Endpoint\" \"" + DefaultEndpoint + "\" --id " + UserSecretsId
    + "\n"
    + "dotnet user-secrets set \"AI:Model\" \"" + DefaultModel + "\" --id " + UserSecretsId
    + "\n"
    + "dotnet user-secrets set \"AI:ApiKey\" \"<your-api-key>\" --id " + UserSecretsId;

  public const string AdminAiSentence = "Or open Admin → AI.";

  public const string AdminAiPath = "/Admin/AI";

  public const string AssistantOffProblemType = "urn:timewarp:problem:assistant-off";

  public const string MemberNotAvailable = "The assistant isn't available yet.";

  public const string DeployedSetupHint =
    "Set AI__Endpoint, AI__Model, and AI__ApiKey as environment variables or container-app secrets.";

  public static string HostSetupText(bool development) =>
    development ? SetupCommand : DeployedSetupHint;

  public const bool RecordChats = false;

  public const string PrivacyNotice = "Chats are recorded.";

  public const string PrivacyUrl = "";

#if postgres
  public const string SupportUrl = "/Feedback";
#else
  public const string SupportUrl = "";
#endif

  public const int CredentialLifetimeMinutes = 720;
}
