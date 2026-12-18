#region Purpose
// Reports whether the server can call the chat API, plus the command that sets the key. Never returns the key.
#endregion

#region Design
// The WASM client cannot see user-secrets. This GET is the only signal Ask uses. Configured is
// true when a key is present, or when the Development/Testing fake upstream is explicitly on.
// SetupCommand is the exact Development command, or the host-variable sentence outside Development.
// It never includes the Admin → AI sentence. AdminHint is that sentence when this host can store
// a key, and null otherwise. The mock factory stays the Development command with no admin sentence.
// The client falls back to DeployedSetupHint when the server omits SetupCommand, so a blank answer
// never shows the user-secrets id.
// Model is the resolved target's model id when Configured is true, and null otherwise.
// Endpoint is the host chat target's base URL when Configured is true and the host target won,
// and null otherwise: a site or user endpoint is not sent to every Ask user. The API key is never
// returned. ManagedByHost is true when the host chat target is the active target.
// RecordChats, PrivacyNotice, and PrivacyUrl come from AI configuration (task 347); SupportUrl and
// CredentialLifetimeMinutes are template settings. The notice is shown only when RecordChats is
// true, and PrivacyUrl is null when the app has no privacy page. StarterPrompts (task 348) is the
// normalized AI:StarterPrompts list, or the template defaults. The key is still never returned.
// CanSetUp (task 635) is whether the caller holds settings.write. When false, SetupCommand is
// empty and AdminHint null, and KeyHint names only Profile or an administrator, so Ask shows a
// member a plain message. While the assistant is turned off the endpoint answers the
// AssistantOff problem instead of a Response.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[System.Diagnostics.CodeAnalysis.SuppressMessage(
  "Design",
  "CA1056:URI-like properties should not be strings",
  Justification = "SupportUrl is a relative app path or an absolute href, copied as text into the anchor.")]
[ApiEndpoint]
[EndpointAuthorize
(
  Policy = AiChatDefaults.AuthenticatedPolicy,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class GetAgentChatConfiguration
{
  [ApiRoute("api/agent-chat/configuration", HttpVerb.Get)]
  [Operation("agent-chat.get-configuration", Description = "Read whether Ask can call the chat API and how to set it up.", Group = "agent-chat")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Response : BaseResponse
  {
    [Description("Whether the server can call the chat API.")]
    public bool Configured { get; set; }

    [Description("Whether the caller may change site settings (settings.write), and so sees the setup text.")]
    public bool CanSetUp { get; set; }

    [Description("Command that sets the chat API key. Empty when CanSetUp is false.")]
    public string SetupCommand { get; set; } = null!;

    [Description("Separate from SetupCommand. Null when this host cannot store an admin key, or when the mode is Required.")]
    public string? AdminHint { get; set; }

    [Description("Whose key to set when Ask is not configured. Null when a key resolved.")]
    public string? KeyHint { get; set; }

    [Description("Model id of the resolved chat target, when known.")]
    public string? Model { get; set; }

    [Description("Base URL of the host chat target, when it is the active target. Never the API key.")]
    public string? Endpoint { get; set; }

    [Description("True when the deployment host chat target is the one Ask uses.")]
    public bool ManagedByHost { get; set; }

    [Description("Whether chats are recorded.")]
    public bool RecordChats { get; set; }

    [Description("Privacy notice shown to the user, when set.")]
    public string? PrivacyNotice { get; set; }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
      "Design",
      "CA1056:URI-like properties should not be strings",
      Justification = "PrivacyUrl is a relative app path or an absolute href, copied as text into the anchor.")]
    [Description("Link to the privacy policy, when set.")]
    public string? PrivacyUrl { get; set; }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
      "Design",
      "CA1056:URI-like properties should not be strings",
      Justification = "SupportUrl is a relative app path or an absolute href, copied as text into the anchor.")]
    [Description("Link to support.")]
    public string SupportUrl { get; set; } = AiChatDefaults.SupportUrl;

    [Description("Minutes a browser credential stays valid.")]
    public int CredentialLifetimeMinutes { get; set; } = AiChatDefaults.CredentialLifetimeMinutes;

    [Description("Prompts shown in the empty Ask state.")]
    public IReadOnlyList<AgentChatStarterPrompt> StarterPrompts { get; set; } = AgentChatStarterPrompts.Defaults;
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response
    {
      Configured = false,
      CanSetUp = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = null,
      RecordChats = AiChatDefaults.RecordChats,
      PrivacyNotice = AiChatDefaults.PrivacyNotice,
      PrivacyUrl = null,
      SupportUrl = AiChatDefaults.SupportUrl,
      CredentialLifetimeMinutes = AiChatDefaults.CredentialLifetimeMinutes,
      StarterPrompts = AgentChatStarterPrompts.Defaults
    };
}
