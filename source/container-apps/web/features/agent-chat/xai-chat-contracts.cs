#region Purpose
// Shared xAI chat constants: configuration keys, the default model, and the setup hint.
#endregion

#region Design
// The key name, the web-server project path and its user-secrets id are duplicated by dev-cli (it
// must not reference this assembly). Checked https://docs.x.ai/docs/models on 2026-10-09: grok-4.7 is the current
// recommended chat and code model, and the alias tracks the latest stable release, so the
// template default is not a dated snapshot. XAI:Model overrides it. The endpoint is the
// OpenAI-compatible API at https://api.x.ai/v1.
// AuthenticatedPolicy repeats IdentitySessionDefaults.AuthenticatedPolicy. Contracts cannot
// reference that server type. TWA0024 constant-folds the attribute against the server AddPolicy.
// The relay accepts identity-session and mock-identity-session only. Agent-token is omitted so
// an agent bearer cannot spend the Grok key.
// HostSetupText is the copy-paste command in Development and the XAI__ApiKey sentence everywhere
// else. Neither includes the Admin → AI sentence. That sentence is separate, and only when this
// host can store an admin key. DeployedSetupHint does not include the user-secrets id.
// ApiKeyKey: User-secrets and configuration key for the xAI API key. Never written to appsettings.
// DeployedSetupHint: Shown outside Development. Names the environment variable. Does not include the user-secrets id or AdminAiSentence.
// HostSetupText: The copy-paste command in Development, otherwise DeployedSetupHint. Does not include AdminAiSentence.
// PrivacyNotice: Shown in Ask only when RecordChats is true. XAI:PrivacyNotice overrides it.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[Description("Configuration keys and the setup hint for the xAI relay.")]
public static class XaiChatDefaults
{
  public const string SectionName = "XAI";

  public const string ApiKeyKey = "XAI:ApiKey";

  public const string ModelKey = "XAI:Model";

  public const string EndpointKey = "XAI:Endpoint";

  public const string DefaultModel = "grok-4.7";

  public const string DefaultEndpoint = "https://api.x.ai/v1";

  public const string SpeechToTextPath = "/stt";

  public const string SpeechToTextModel = "grok-voice-transcribe-2.0";

  public const string AuthenticatedPolicy = "identity-session-authenticated";

  public const string ProjectPath = "source/container-apps/web/projects/web-server/web-server.csproj";

  public const string UserSecretsId = "0e53fdd3-6f93-4d5a-9c86-040621f7929e";

  public const string SetupCommand =
    "dotnet user-secrets set \"XAI:ApiKey\" \"<your-xai-key>\" --id " + UserSecretsId;

  public const string AdminAiSentence = "Or open Admin → AI.";

  public const string DeployedSetupHint =
    "Set XAI__ApiKey as an environment variable or a container-app secret.";

  public static string HostSetupText(bool development) =>
    development ? SetupCommand : DeployedSetupHint;

  public const bool RecordChats = false;

  public const string PrivacyNotice = "Chats are recorded.";

  public const string PrivacyUrl = "";

  public const string SupportUrl = "/Feedback";

  public const int CredentialLifetimeMinutes = 720;
}
