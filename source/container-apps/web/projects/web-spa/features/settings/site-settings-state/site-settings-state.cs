#region Purpose
// SPA cache of the site-settings singleton for Admin Authentication, Link Microsoft 365, and the required passkey gate.
#endregion

#region Design
// The store holds the fetched GetSiteSettings.Response, not a flattened copy of its fields.
// Fetch assigns it. UpdateSiteSettings, UpdateAssistantName, and UpdateXaiByokMode replace it
// with a new response, because Version is get-only and a page that already holds the previous
// instance must see the change. Configuration* stay on that response: they are the bound Entra
// section, not fields the authentication command edits. AssistantName and XaiByokMode stay on
// it for the same reason. The unsaved authentication form, including accepted tenants, lives on
// the page's UpdateSiteSettings.Command. ResolveEntraTenant records ResolvedTenant or
// AcceptedTenantsMessage; the page applies that result to its command. TenantLookupCount
// advances once per completed lookup so the page applies each result once. SaveFailed,
// AssistantNameSaveFailed, and XaiByokModeSaveFailed are the page-facing flags for those writes.
// Labels read AgentSurfaceState.AssistantName from the public query, not this snapshot.
// SetupChecklist rides the fetched response. UpdateSiteSettings and
// MarkAuthenticationSetupIntended replace it, because a save or a mark changes which rows
// still show. Other revises keep the list already on the snapshot.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[StateAccess]
public sealed partial class SiteSettingsState : State<SiteSettingsState>
{
  public GetSiteSettings.Response? SiteSettingsResponse { get; private set; }

  public bool SaveFailed { get; private set; }

  public bool AssistantNameSaveFailed { get; private set; }

  public bool XaiByokModeSaveFailed { get; private set; }

  public EntraAcceptedTenant? ResolvedEntraAcceptedTenant { get; private set; }

  public string? AcceptedTenantsMessage { get; private set; }

  public int TenantLookupCount { get; private set; }

  public bool HasSnapshot => SiteSettingsResponse is not null;

  public bool ConfigurationEnabledDiffers =>
    SiteSettingsResponse is { } settingsResponse && settingsResponse.ConfigurationEnabled != settingsResponse.EntraSignInEnabled;

  public bool ConfigurationAllowBootstrapDiffers =>
    SiteSettingsResponse is { } settingsResponse && settingsResponse.ConfigurationAllowBootstrap != settingsResponse.EntraAllowBootstrap;

  public string ConfigurationTenantLabel =>
    SiteSettingsResponse is { } settingsResponse
      ? SiteSettingsConfigurationDrift.FormatTenantLabel(
        settingsResponse.ConfigurationTenantDisplayName,
        settingsResponse.ConfigurationTenantDomain,
        settingsResponse.ConfigurationTenantId)
      : SiteSettingsConfigurationDrift.FormatTenantLabel(null, null, null);

  public override void Initialize()
  {
    SiteSettingsResponse = null;
    SaveFailed = false;
    AssistantNameSaveFailed = false;
    XaiByokModeSaveFailed = false;
    ResolvedEntraAcceptedTenant = null;
    AcceptedTenantsMessage = null;
    TenantLookupCount = 0;
  }

  private void ReviseSiteSettings
  (
    string? assistantName = null,
    long? version = null,
    XaiByokMode? xaiByokMode = null,
    bool? entraSignInEnabled = null,
    bool? entraAllowBootstrap = null,
    PasskeyPromptMode? passkeyPromptMode = null,
    EntraTenantAcceptanceMode? entraTenantAcceptanceMode = null,
    IReadOnlyList<EntraAcceptedTenant>? entraAcceptedTenants = null,
    bool? allowNewPasskeyAccounts = null,
    IReadOnlyList<AuthenticationSetupChecklistItem>? setupChecklist = null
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
      currentResponse.ConfigurationEnabled,
      currentResponse.ConfigurationAllowBootstrap,
      entraTenantAcceptanceMode ?? currentResponse.EntraTenantAcceptanceMode,
      tenants,
      xaiByokMode ?? currentResponse.XaiByokMode,
      allowNewPasskeyAccounts ?? currentResponse.AllowNewPasskeyAccounts,
      setupChecklist is null ? [.. currentResponse.SetupChecklist] : [.. setupChecklist]
    );
  }
}
