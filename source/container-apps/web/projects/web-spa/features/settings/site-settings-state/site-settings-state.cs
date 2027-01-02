#region Purpose
// SPA cache of the site-settings singleton for Admin Authentication, Link Microsoft 365, and the required passkey gate.
#endregion

#region Design
// PublishedFooterLinks is public and survives ClearSiteSettings on sign-out. The authentication
// listener fetches it at startup and after a principal change. FooterLinksRefreshHandler reloads
// it after ResetStore. Failed reads leave the current icons in place without a notification.
// The store holds the fetched GetSiteSettings.Response, not a flattened copy of its fields.
// Fetch assigns it. UpdateSiteSettings, UpdateAssistantName, and UpdateAiByokMode replace it
// with a new response, because Version is get-only and a page that already holds the previous
// instance must see the change. Configuration* and Microsoft365Wired stay on that response: they
// are the bound Entra section, not fields the authentication command edits. AssistantName and AiByokMode stay on
// it for the same reason. The unsaved authentication form, including accepted tenants, lives on
// the page's UpdateSiteSettings.Command. ResolveEntraTenant records ResolvedTenant or
// AcceptedTenantsMessage; the page previews that result until Add. TenantLookupCount
// advances once per completed lookup so the page applies each result once. The page uses ApiOutcome for saves.
// Labels read AgentSurfaceState.AssistantName from the public query, not this snapshot.
// SetupChecklist rides the fetched response. UpdateSiteSettings and
// MarkAuthenticationSetupIntended replace it, because a save or a mark changes which rows
// still show. Other revises keep the list already on the snapshot.
// UpdateAssistantScopeMode and UpdateAssistantScopeInstructions (task 620) replace the response
// the same way. DefaultScopeInstructions is carried over unchanged.
// UpdateAssistantEnabled (task 635) replaces it the same way with AssistantEnabledSaveFailed.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[StateAccess]
public sealed partial class SiteSettingsState : State<SiteSettingsState>
{
  public GetSiteSettings.Response? SiteSettingsResponse { get; private set; }

  public IReadOnlyList<FooterLink> PublishedFooterLinks { get; private set; } = [];

  public bool AssistantNameSaveFailed { get; private set; }

  public bool AssistantEnabledSaveFailed { get; private set; }

  public EntraAcceptedTenant? ResolvedEntraAcceptedTenant { get; private set; }

  public string? AcceptedTenantsMessage { get; private set; }

  public int TenantLookupCount { get; private set; }

  public bool HasSnapshot => SiteSettingsResponse is not null;

  public override void Initialize()
  {
    PublishedFooterLinks = [];
    ClearProtectedSnapshot();
  }

  private void ClearProtectedSnapshot()
  {
    SiteSettingsResponse = null;
    SetupBookmark = null;
    BookmarkUnavailable = false;
    AssistantNameSaveFailed = false;
    AssistantEnabledSaveFailed = false;
    ResolvedEntraAcceptedTenant = null;
    AcceptedTenantsMessage = null;
    TenantLookupCount = 0;
  }

  private void ReviseSiteSettings
  (
    string? assistantName = null,
    long? version = null,
    AiByokMode? aiByokMode = null,
    bool? entraSignInEnabled = null,
    bool? entraAllowBootstrap = null,
    PasskeyPromptMode? passkeyPromptMode = null,
    EntraTenantAcceptanceMode? entraTenantAcceptanceMode = null,
    IReadOnlyList<EntraAcceptedTenant>? entraAcceptedTenants = null,
    PasskeyAudience? passkeyAudience = null,
    IReadOnlyList<AuthenticationSetupChecklistItem>? setupChecklist = null,
    AssistantScopeMode? assistantScopeMode = null,
    string? scopeInstructions = null,
    bool? assistantEnabled = null,
    bool? registrationConfirmed = null,
    List<FooterLink>? footerLinks = null
  )
  {
    if (SiteSettingsResponse is not { } currentResponse)
    {
      return;
    }

    List<EntraAcceptedTenant> tenants = entraAcceptedTenants is null
      ? currentResponse.EntraAcceptedTenants
      : [.. entraAcceptedTenants];
    SiteSettingsResponse = new GetSiteSettings.Response
    (
      entraSignInEnabled ?? currentResponse.EntraSignInEnabled,
      entraAllowBootstrap ?? currentResponse.EntraAllowBootstrap,
      passkeyPromptMode ?? currentResponse.PasskeyPromptMode,
      assistantName ?? currentResponse.AssistantName,
      version ?? currentResponse.Version,
      currentResponse.ConfigurationTenantId,
      currentResponse.ConfigurationTenantDisplayName,
      currentResponse.ConfigurationTenantDomain,
      currentResponse.ConfigurationHomeTenantId,
      currentResponse.Microsoft365Wired,
      entraTenantAcceptanceMode ?? currentResponse.EntraTenantAcceptanceMode,
      tenants,
      aiByokMode ?? currentResponse.AiByokMode,
      passkeyAudience ?? currentResponse.PasskeyAudience,
      setupChecklist is null ? [.. currentResponse.SetupChecklist] : [.. setupChecklist],
      assistantScopeMode ?? currentResponse.AssistantScopeMode,
      scopeInstructions ?? currentResponse.ScopeInstructions,
      currentResponse.DefaultScopeInstructions,
      assistantEnabled ?? currentResponse.AssistantEnabled,
      footerLinks ?? currentResponse.FooterLinks
    )
    {
      SetupSteps = currentResponse.SetupSteps,
      MicrosoftInstructions = currentResponse.MicrosoftInstructions,
      MicrosoftStatus = currentResponse.MicrosoftStatus,
      SignInOrigin = currentResponse.SignInOrigin,
      RegistrationClient = currentResponse.RegistrationClient,
      RegistrationConfirmed = registrationConfirmed ?? currentResponse.RegistrationConfirmed
    };
  }
}
