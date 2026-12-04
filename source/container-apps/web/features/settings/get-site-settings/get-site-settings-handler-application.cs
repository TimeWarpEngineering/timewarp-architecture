#region Purpose
// Server-side handler for GetSiteSettings: return the singleton snapshot (seeded on first read).
#endregion

#region Design
// Application takes ISiteSettingsStore, not PostgresDbContext. The registered store is
// SeedOnReadSiteSettingsStore (task 254), so an empty store is seeded from Authentication:Entra
// on this read — no boot-ordering dependency. A null read now means the table is not migrated
// yet (42P01) and returns Unavailable, HTTP 503.
// Configuration tenant fields come from bound EntraAuthenticationOptions. ConfigurationEnabled
// reports whether SignInOptions lists Microsoft365. CrossSliceReference on Handler.
// The same read evaluates the authentication setup checklist. A stored intended id whose
// condition is false is dropped on this read, and that write advances Version. The response
// lists only the rows still showing.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.GetSiteSettings;

public sealed class GetSiteSettings
{
  [CrossSliceReference(
    typeof(EntraAuthenticationOptions),
    "Projects bound Authentication:Entra tenant fields onto GetSiteSettings so Admin/Authentication can show the app-registration tenant without a second endpoint.")]
  [CrossSliceReference(
    typeof(SignInOptions),
    "ConfigurationEnabled reports whether SignInOptions lists Microsoft365.")]
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly IOptions<EntraAuthenticationOptions> Options;
    private readonly IOptions<SignInOptions> SignInOptions;

    public Handler(
      ISiteSettingsStore siteSettingsStore,
      IOptions<EntraAuthenticationOptions> options,
      IOptions<SignInOptions> signInOptions)
    {
      SiteSettingsStore = siteSettingsStore;
      Options = options;
      SignInOptions = signInOptions;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      _ = request;
      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken)
        .ConfigureAwait(false);
      if (siteSettings is null)
      {
        return SiteSettingsProblems.Unavailable();
      }

      bool microsoft365Configured = SignInOptions.Value.Lists(SignInMethod.Microsoft365);
      List<string> stillIntended = AuthenticationSetupChecklist.IntendedStillInEffect(
        siteSettings.AuthenticationSetupIntendedItemIds,
        siteSettings,
        microsoft365Configured);
      if (!stillIntended.SequenceEqual(siteSettings.AuthenticationSetupIntendedItemIds))
      {
        siteSettings.ReplaceAuthenticationSetupIntended(stillIntended);
        try
        {
          await SiteSettingsStore.UpdateAsync(siteSettings, cancellationToken).ConfigureAwait(false);
        }
        catch (ConcurrencyConflictException)
        {
        }

        siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false) ?? siteSettings;
      }

      return ToResponse(siteSettings, Options.Value, SignInOptions.Value);
    }

    private static Response ToResponse(
      SiteSettings siteSettings,
      EntraAuthenticationOptions configuredEntraAuthenticationOptions,
      SignInOptions signInOptions)
    {
      string? tenantId = string.IsNullOrWhiteSpace(configuredEntraAuthenticationOptions.TenantId) ? null : configuredEntraAuthenticationOptions.TenantId.Trim();
      string? displayName = string.IsNullOrWhiteSpace(configuredEntraAuthenticationOptions.TenantDisplayName)
        ? null
        : configuredEntraAuthenticationOptions.TenantDisplayName.Trim();
      string? domain = string.IsNullOrWhiteSpace(configuredEntraAuthenticationOptions.TenantDomain) ? null : configuredEntraAuthenticationOptions.TenantDomain.Trim();
      return new(
        entraSignInEnabled: siteSettings.EntraSignInEnabled,
        entraAllowBootstrap: siteSettings.EntraAllowBootstrap,
        passkeyPromptMode: siteSettings.PasskeyPromptMode,
        assistantName: siteSettings.AssistantName,
        version: siteSettings.Version,
        configurationTenantId: tenantId,
        configurationTenantDisplayName: displayName,
        configurationTenantDomain: domain,
        configurationEnabled: signInOptions.Lists(SignInMethod.Microsoft365),
        configurationAllowBootstrap: configuredEntraAuthenticationOptions.AllowBootstrap,
        entraTenantAcceptanceMode: siteSettings.EntraTenantAcceptanceMode,
        entraAcceptedTenants: [.. siteSettings.EntraAcceptedTenants],
        xaiByokMode: siteSettings.XaiByokMode,
        allowNewPasskeyAccounts: siteSettings.AllowNewPasskeyAccounts,
        setupChecklist: AuthenticationSetupChecklist.Visible(
          siteSettings,
          signInOptions.Lists(SignInMethod.Microsoft365)));
    }
  }
}
