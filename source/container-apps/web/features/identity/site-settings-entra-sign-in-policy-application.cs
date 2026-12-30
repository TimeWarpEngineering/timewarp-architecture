#region Purpose
// Default IEntraSignInPolicy: site-settings offer/bootstrap plus admin tenant acceptance.
#endregion

#region Design
// The registered store creates the default row on first read (SeedOnReadSiteSettingsStore, task
// 254), so an emptied table evaluates against the defaults. A null read (table not migrated, or a
// host wired without the decorator) is treated as disabled. Check the switch again on completion
// because an administrator may turn sign-in off while the browser is away or awaiting confirmation.
// SyncHit, Link, and BootstrapCreate call SiteSettings.AcceptsEntraTenant with the home tenant:
// Restricted accepts the token tid when it is the home tenant (EntraAuthenticationOptions.HomeTenantId,
// read from the bound options on each call) or in EntraAcceptedTenants (the domain is
// display-only). Any accepts any non-empty tid. BootstrapCreate also requires EntraAllowBootstrap.
// Untrusted title stays "Untrusted tenant"; bootstrap title stays "Bootstrap not allowed"
// (219-002 tests). Issuer pinning stays in EntraIssuerValidator.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class SiteSettingsEntraSignInPolicy : IEntraSignInPolicy
{
  private readonly ISiteSettingsStore SiteSettingsStore;
  private readonly IOptions<EntraAuthenticationOptions> EntraAuthenticationOptions;

  public SiteSettingsEntraSignInPolicy(
    ISiteSettingsStore siteSettingsStore,
    IOptions<EntraAuthenticationOptions> entraAuthenticationOptions)
  {
    SiteSettingsStore = siteSettingsStore;
    EntraAuthenticationOptions = entraAuthenticationOptions;
  }

  public async Task<EntraSignInDecision> EvaluateAsync(
    EntraSignInMode entraSignInMode,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid? tenantId,
    CancellationToken cancellationToken = default)
  {
    SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);

    if (siteSettings is not { EntraSignInEnabled: true })
    {
      return EntraSignInDecision.Refuse(IdentityProblems.SignInDisabled());
    }

    if (entraSignInMode == EntraSignInMode.Challenge)
    {
      return EntraSignInDecision.Allow(EntraAuthenticationOptions.Value.UseOrganizations(siteSettings));
    }

    if (tenantId is null || !siteSettings.AcceptsEntraTenant(tenantId.Value, EntraAuthenticationOptions.Value.HomeTenantId))
    {
      return EntraSignInDecision.Refuse(IdentityProblems.UntrustedTenant());
    }

    if (entraSignInMode == EntraSignInMode.BootstrapCreate && !siteSettings.EntraAllowBootstrap)
    {
      return EntraSignInDecision.Refuse(IdentityProblems.BootstrapNotAllowed());
    }

    return EntraSignInDecision.Allow();
  }
}
