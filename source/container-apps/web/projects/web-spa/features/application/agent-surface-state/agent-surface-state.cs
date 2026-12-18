#region Purpose
// Shell state for a WebMCP confirmation, for whether Ask can call a model, and for the assistant's
// name and avatar.
#endregion

#region Design
// One pending call at a time, identified by PendingWebMcpCallId (the WebMcpApprovalGate id). The banner
// shows the tool and the bound argument values the dispatcher will execute, and answers with the
// id it rendered. ResolveApproval clears the state only for the matching id and releases that call
// in the gate. SyncWebMcp republishes the page's tools after navigation and stores the page-body
// summary in PageSurfaceJson with the route it describes in PageSurfacePath. The dispatcher cancels a pending page-bound call when the location
// changes. PageSurfaceJson stays null until that walk succeeds.
// ChatReadiness is the task 289 probe. It starts Unknown. LoadChatConfiguration maps the outcome
// through ChatReadinessProbe (task 293): Configured, NotConfigured (server says no key),
// Unauthenticated, which is HTTP 401, or Error, and ChatProblem keeps the Error text. AuthenticationStateListener
// re-runs the probe on every sign-in and sign-out. Ask renders from this, not from IChatClient.
// The docked panel, its edit mode, and its conversation credential live here because TimeWarpPage
// remounts on navigation. The transcript does not: it is AskConversationThreads, keyed by
// ConversationGeneration. EditMode is shared by the in-app chat and WebMCP; closing the panel
// resets it to AskBeforeEditing. Listing tools does not read the credential. New conversation
// clears it and bumps ConversationGeneration so the panel rebuilds on an empty thread.
// PrivacyNoticeDismissed mirrors a browser local-storage flag (task 347): DismissPrivacyNotice
// writes it and LoadPrivacyNoticeDismissal reads it back when Ask first renders, so a dismissed
// notice stays dismissed across reloads in this browser. StarterPrompts (task 348) is the Ask
// empty-state list; it holds the template defaults until a server answer replaces it.
// AssistantName and AssistantAvatar (task 361) are the one source for every assistant label: the
// top-bar button, the derived Ctrl-K row (AskAssistantDisplayOverride), the panel header, the
// greeting, the answer-bar feedback titles and the instructions. They come from the anonymous
// GetAssistantIdentity query (LoadAssistantIdentity). The name starts as the default, Akili, and
// the avatar as null (the header then shows its fallback mark) until the server answers.
// ComposerFocusPending (task 381) is the open's focus request: OpenAskPanel sets it, CloseAskPanel
// clears it, and AgentAsk clears it (ClearComposerFocus) once the composer took focus or the panel
// settled in a state with no composer. It is state, not a panel field, because TimeWarpPage
// remounts the panel on navigation and a remount must not refocus.
// AssistantIdentityRefreshHandler reloads them after a successful UpdateAssistantName and after
// ResetStore, whose Store.Reset puts them back to those defaults.
// ChatTargetRefreshHandler reloads chat configuration after a successful admin set or clear.
// ChatAdminHint: Admin → AI sentence from the probe. Null when this host cannot store a key.
// AssistantEnabled (task 635) is whether the administrator has the assistant on. It comes from the
// anonymous GetAssistantIdentity (LoadAssistantIdentity), so it reaches signed-out visitors too,
// and a configuration probe refused with the AssistantOff problem sets it false as well. While it
// is false the top-bar Ask button, the docked panel and the Ctrl-K Ask row do not render, and
// OpenAskPanel does nothing. It starts true, the server default, until the first answer: a site
// that turned Ask off can show the button until that answer, which arrives with the first load.
// ChatCanSetUp is the probe's CanSetUp (settings.write): the not-configured state shows the setup
// hint and the Admin → AI link only then, and a plain sentence otherwise.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[StateAccess]
public sealed partial class AgentSurfaceState : State<AgentSurfaceState>
{
  public WebMcpCallId? PendingWebMcpCallId { get; private set; }

  public string? PendingToolName { get; private set; }

  public string? PendingArgumentsJson { get; private set; }

  public bool HasPendingApproval => PendingWebMcpCallId is not null;

  public CatalogAgentReadiness ChatCatalogAgentReadiness { get; private set; }

  public string ChatSetupCommand { get; private set; } = AiChatDefaults.DeployedSetupHint;

  public string? ChatAdminHint { get; private set; }

  public string? ChatKeyHint { get; private set; }

  public string? ChatModel { get; private set; }

  public string? ChatEndpoint { get; private set; }

  public bool ChatManagedByHost { get; private set; }

  public string? ChatProblem { get; private set; }

  public bool ChatCanSetUp { get; private set; }

  public bool AssistantEnabled { get; private set; } = true;

  public bool IsPanelOpen { get; private set; }

  public bool IsPanelExpanded { get; private set; }

  public bool ComposerFocusPending { get; private set; }

  public AgentEditMode AgentEditMode { get; private set; }

  public AgentConversationId? AgentConversationId { get; private set; }

  public PrincipalId? ConversationPrincipalId { get; private set; }

  public string[] ConversationScopes { get; private set; } = [];

  public DateTimeOffset? ConversationExpiresAt { get; private set; }

  public string? ConversationDisplayName { get; private set; }

  public int ConversationGeneration { get; private set; }

  public bool RecordChats { get; private set; }

  public string? PrivacyNotice { get; private set; } = AiChatDefaults.PrivacyNotice;

  [SuppressMessage(
    "Design",
    "CA1056:URI-like properties should not be strings",
    Justification = "PrivacyUrl is a relative app path or an absolute href, copied as text into the anchor.")]
  public string? PrivacyUrl { get; private set; }

  [SuppressMessage(
    "Design",
    "CA1056:URI-like properties should not be strings",
    Justification = "SupportUrl is a relative app path or an absolute href, copied as text into the anchor.")]
  public string SupportUrl { get; private set; } = AiChatDefaults.SupportUrl;

  public int CredentialLifetimeMinutes { get; private set; } = AiChatDefaults.CredentialLifetimeMinutes;

  public bool PrivacyNoticeDismissed { get; private set; }

  public IReadOnlyList<AgentChatStarterPrompt> StarterPrompts { get; private set; } = AgentChatStarterPrompts.Defaults;

  public string AssistantName { get; private set; } = AssistantNameRules.Default;

  public string? AssistantAvatar { get; private set; }

  public string AskLabel => $"Ask {AssistantName}";

  public string? PageSurfaceJson { get; private set; }

  public string? PageSurfacePath { get; private set; }

  public AgentConversationCredential? AgentConversationCredential
  {
    get
    {
      if (AgentConversationId is null || ConversationPrincipalId is null || ConversationExpiresAt is null)
      {
        return null;
      }

      return new AgentConversationCredential(
        AgentConversationId.Value,
        ConversationPrincipalId.Value,
        ConversationScopes.ToArray(),
        ConversationDisplayName ?? AgentConversationCredentialIssuer.DefaultDisplayName,
        ConversationExpiresAt.Value);
    }
  }

  public AgentSurfaceState() { }

  public override void Initialize()
  {
    PendingWebMcpCallId = null;
    PendingToolName = null;
    PendingArgumentsJson = null;
    ChatCatalogAgentReadiness = CatalogAgentReadiness.Unknown;
    ChatSetupCommand = AiChatDefaults.DeployedSetupHint;
    ChatAdminHint = null;
    ChatKeyHint = null;
    ChatModel = null;
    ChatEndpoint = null;
    ChatManagedByHost = false;
    ChatProblem = null;
    ChatCanSetUp = false;
    AssistantEnabled = true;
    IsPanelOpen = false;
    IsPanelExpanded = false;
    ComposerFocusPending = false;
    AgentEditMode = AgentEditMode.AskBeforeEditing;
    AgentConversationId = null;
    ConversationPrincipalId = null;
    ConversationScopes = [];
    ConversationExpiresAt = null;
    ConversationDisplayName = null;
    ConversationGeneration = 0;
    RecordChats = false;
    PrivacyNotice = AiChatDefaults.PrivacyNotice;
    PrivacyUrl = null;
    SupportUrl = AiChatDefaults.SupportUrl;
    CredentialLifetimeMinutes = AiChatDefaults.CredentialLifetimeMinutes;
    PrivacyNoticeDismissed = false;
    StarterPrompts = AgentChatStarterPrompts.Defaults;
    AssistantName = AssistantNameRules.Default;
    AssistantAvatar = null;
    PageSurfaceJson = null;
    PageSurfacePath = null;
  }
}
