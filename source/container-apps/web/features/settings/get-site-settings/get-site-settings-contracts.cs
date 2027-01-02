#region Purpose
// Authenticated read of the site-settings singleton plus the bound Authentication:Entra snapshot.
#endregion

#region Design
// SettingsRead (every human role has it as self-service). Does not expose this payload
// anonymously — the login page uses GetSignInMethods (the method list). Version is the
// optimistic-concurrency token the editor must round-trip on UpdateSiteSettings.
// Slice: Features.Settings (own product slice). Store lives in TimeWarp.Identity so Identity
// policy can read it without TWA0009. SPA SettingsPage (Link Microsoft 365 / passkey prompt)
// and Admin/Authentication (policy editor + app-registration tenant line) both call this
// contract (other assembly, free). Configuration* fields and Microsoft365Wired are the bound Entra
// section, not persisted policy — they are not on ISiteSettingsDetails and are not sent on Update.
// Microsoft365Wired is Authentication:Entra:ClientId being set. ConfigurationHomeTenantId comes from
// EntraAuthenticationOptions.HomeTenantId, which tenant acceptance always accepts in Restricted mode;
// the page shows it as a fixed row beside the stored list.
// Response also implements IAssistantNameDetails and IAiByokModeDetails. Those commands'
// generated From copies the one field from this whole response, and CopyBeyondDetails copies
// Version. The name and the mode stay off ISiteSettingsDetails so an authentication save
// cannot round-trip them. PasskeyAudience is on ISiteSettingsDetails, so this response and
// UpdateSiteSettings both carry it. The constructor default is Anyone.
// SetupChecklist is the administrator setup rows still worth a decision (task 554). It is
// computed, not part of ISiteSettingsDetails, so an authentication save does not round-trip it.
// Admin → Setup renders it (task 615); an empty list there reads "Nothing is waiting."
// Task 620: the response also implements IAssistantScopeModeDetails and
// IAssistantScopeInstructionsDetails for those two commands' From. DefaultScopeInstructions is
// AssistantScopeDefaults.Instructions, so the AI page and an API caller can show the text the relay
// sends when the stored ScopeInstructions is empty.
// Task 635: AssistantEnabled is read by the AI page toggle. The constructor default is true, the
// SiteSettings default.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsRead,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class GetSiteSettings
{
  [ApiRoute("api/settings", HttpVerb.Get)]
  [Operation("site-settings.get", Description = "Read the site settings and the bound Entra configuration.", Group = "settings")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed partial class Response : ISiteSettingsDetails, IAssistantNameDetails, IAiByokModeDetails, IAssistantScopeModeDetails, IAssistantScopeInstructionsDetails
  {
    public bool EntraSignInEnabled { get; set; }
    public bool EntraAllowBootstrap { get; set; }
    public PasskeyPromptMode PasskeyPromptMode { get; set; }
    public string AssistantName { get; set; }
    public EntraTenantAcceptanceMode EntraTenantAcceptanceMode { get; set; }
    public List<EntraAcceptedTenant> EntraAcceptedTenants { get; set; } = [];
    public PasskeyAudience PasskeyAudience { get; set; }
    public AiByokMode AiByokMode { get; set; }
    public AssistantScopeMode AssistantScopeMode { get; set; }
    public string ScopeInstructions { get; set; }
    public List<FooterLink> FooterLinks { get; }
    public bool AssistantEnabled { get; set; }
    [Description("The built-in scope text Ask uses when ScopeInstructions is empty.")]
    public string DefaultScopeInstructions { get; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; }
    [Description("Configured Entra tenant id, when set.")]
    public string? ConfigurationTenantId { get; }
    [Description("Public Microsoft application ID to use when confirming support for work accounts from any organization.")]
    public string? RegistrationClient { get; init; }
    [Description("True when an administrator confirmed that the current Microsoft registration accepts work accounts from any organization.")]
    public bool RegistrationConfirmed { get; set; }
    public string MicrosoftInstructions { get; init; } = "";
    public string MicrosoftStatus { get; init; } = "";
    public string? SignInOrigin { get; init; }
    [Description("Display name of the configured Entra tenant, when known.")]
    public string? ConfigurationTenantDisplayName { get; }
    [Description("Primary domain of the configured Entra tenant, when known.")]
    public string? ConfigurationTenantDomain { get; }
    [Description("Restricted mode always accepts the configured home tenant. A tenant GUID in Authentication:Entra:TenantId identifies the home tenant. For organizations or common, Authentication:Entra:RegistrationHomeTenantId identifies it. Without a home tenant, Restricted mode accepts only listed tenants.")]
    [ExternalId("Microsoft Entra mints the tenant id.")]
    public Guid? ConfigurationHomeTenantId { get; }
    [Description("Whether Microsoft 365 is wired: Authentication:Entra:ClientId is set.")]
    public bool Microsoft365Wired { get; }

    [Description("Administrator setup rows still worth a decision. Empty when nothing is waiting.")]
    public List<AuthenticationSetupChecklistItem> SetupChecklist { get; }

    [Description("Setup steps in walkthrough order for this site and its enabled features.")]
    public List<SetupStep> SetupSteps { get; init; } = [];

    public Response(
      bool entraSignInEnabled,
      bool entraAllowBootstrap,
      PasskeyPromptMode passkeyPromptMode,
      string assistantName,
      long version,
      string? configurationTenantId = null,
      string? configurationTenantDisplayName = null,
      string? configurationTenantDomain = null,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? configurationHomeTenantId = null,
      bool microsoft365Wired = false,
      EntraTenantAcceptanceMode entraTenantAcceptanceMode = EntraTenantAcceptanceMode.Restricted,
      List<EntraAcceptedTenant>? entraAcceptedTenants = null,
      AiByokMode aiByokMode = AiByokMode.Allow,
      PasskeyAudience passkeyAudience = PasskeyAudience.Anyone,
      List<AuthenticationSetupChecklistItem>? setupChecklist = null,
      AssistantScopeMode assistantScopeMode = AssistantScopeMode.InstructionsOnly,
      string scopeInstructions = "",
      string? defaultScopeInstructions = null,
      bool assistantEnabled = true,
      List<FooterLink>? footerLinks = null)
    {
      EntraSignInEnabled = entraSignInEnabled;
      EntraAllowBootstrap = entraAllowBootstrap;
      PasskeyPromptMode = passkeyPromptMode;
      AssistantName = assistantName;
      EntraTenantAcceptanceMode = entraTenantAcceptanceMode;
      EntraAcceptedTenants = entraAcceptedTenants is null ? [] : [.. entraAcceptedTenants];
      AiByokMode = aiByokMode;
      PasskeyAudience = passkeyAudience;
      SetupChecklist = setupChecklist is null ? [] : [.. setupChecklist];
      AssistantScopeMode = assistantScopeMode;
      ScopeInstructions = scopeInstructions ?? "";
      DefaultScopeInstructions = defaultScopeInstructions ?? AssistantScopeDefaults.Instructions;
      AssistantEnabled = assistantEnabled;
      FooterLinks = footerLinks ?? [.. FooterLink.Placeholders()];
      Version = version;
      ConfigurationTenantId = configurationTenantId;
      ConfigurationTenantDisplayName = configurationTenantDisplayName;
      ConfigurationTenantDomain = configurationTenantDomain;
      ConfigurationHomeTenantId = configurationHomeTenantId;
      Microsoft365Wired = microsoft365Wired;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(
      entraSignInEnabled: true,
      entraAllowBootstrap: false,
      passkeyPromptMode: PasskeyPromptMode.Soft,
      assistantName: AssistantNameRules.Default,
      version: 0);
  }
}
