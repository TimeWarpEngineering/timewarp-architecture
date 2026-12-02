#region Purpose
// Server-side handler for GetSiteSettings: return the singleton snapshot (seeded on first read).
#endregion

#region Design
// Application takes ISiteSettingsStore, not PostgresDbContext. The registered store is
// SeedOnReadSiteSettingsStore (task 254), so an empty store is seeded from Authentication:Entra
// on this read — no boot-ordering dependency. A null read now means the table is not migrated
// yet (42P01) and returns Unavailable (503).
// Configuration tenant fields come from bound EntraAuthenticationOptions. ConfigurationEnabled
// reports whether SignInOptions lists Microsoft365. CrossSliceReference on Handler.
// The same read evaluates the authentication setup checklist. A stored intended id whose
// condition is false is dropped on this read, and that write advances Version. The response
// lists only the rows still showing.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using TimeWarp.Architecture.Features.Identity.Application;
using TimeWarp.Foundation.Features;
using TimeWarp.Identity;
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
      SiteSettings? settings = await SiteSettingsStore.GetAsync(cancellationToken)
        .ConfigureAwait(false);
      if (settings is null)
      {
        return SiteSettingsProblems.Unavailable();
      }

      bool microsoft365Configured = SignInOptions.Value.Lists(SignInMethod.Microsoft365);
      List<string> stillIntended = AuthenticationSetupChecklist.IntendedStillInEffect(
        settings.AuthenticationSetupIntendedItemIds,
        settings,
        microsoft365Configured);
      if (!stillIntended.SequenceEqual(settings.AuthenticationSetupIntendedItemIds))
      {
        settings.ReplaceAuthenticationSetupIntended(stillIntended);
        try
        {
          await SiteSettingsStore.UpdateAsync(settings, cancellationToken).ConfigureAwait(false);
        }
        catch (ConcurrencyConflictException)
        {
          // Another writer advanced the row. The checklist below is computed from the re-read.
        }

        settings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false) ?? settings;
      }

      return ToResponse(settings, Options.Value, SignInOptions.Value);
    }

    private static Response ToResponse(
      SiteSettings settings,
      EntraAuthenticationOptions configured,
      SignInOptions signInOptions)
    {
      string? tenantId = string.IsNullOrWhiteSpace(configured.TenantId) ? null : configured.TenantId.Trim();
      string? displayName = string.IsNullOrWhiteSpace(configured.TenantDisplayName)
        ? null
        : configured.TenantDisplayName.Trim();
      string? domain = string.IsNullOrWhiteSpace(configured.TenantDomain) ? null : configured.TenantDomain.Trim();
      return new(
        entraSignInEnabled: settings.EntraSignInEnabled,
        entraAllowBootstrap: settings.EntraAllowBootstrap,
        passkeyPromptMode: settings.PasskeyPromptMode,
        assistantName: settings.AssistantName,
        version: settings.Version,
        configurationTenantId: tenantId,
        configurationTenantDisplayName: displayName,
        configurationTenantDomain: domain,
        configurationEnabled: signInOptions.Lists(SignInMethod.Microsoft365),
        configurationAllowBootstrap: configured.AllowBootstrap,
        entraTenantAcceptanceMode: settings.EntraTenantAcceptanceMode,
        entraAcceptedTenants: [.. settings.EntraAcceptedTenants],
        xaiByokMode: settings.XaiByokMode,
        allowNewPasskeyAccounts: settings.AllowNewPasskeyAccounts,
        setupChecklist: AuthenticationSetupChecklist.Visible(
          settings,
          signInOptions.Lists(SignInMethod.Microsoft365)));
    }
  }
}
