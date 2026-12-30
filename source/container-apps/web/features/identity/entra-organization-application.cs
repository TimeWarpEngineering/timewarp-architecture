#region Purpose
// Use the same organization label on linked credentials and on the merge confirmation.
#endregion

#region Design
// The account hint suggests a domain only after success. Discovery must independently
// return the signed tid. Only enrich an existing entry. A concurrent policy save wins.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public static class EntraOrganization
{
  public static EntraAcceptedTenant Describe([ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId,
    SiteSettings? siteSettings, EntraAuthenticationOptions entraAuthenticationOptions)
  {
    ArgumentNullException.ThrowIfNull(entraAuthenticationOptions);
    EntraAcceptedTenant entraAcceptedTenant = siteSettings?.EntraAcceptedTenants.FirstOrDefault(candidateEntraAcceptedTenant => candidateEntraAcceptedTenant.TenantId == tenantId)
      ?? EntraAcceptedTenant.IdOnly(tenantId);
    return tenantId == entraAuthenticationOptions.HomeTenantId
      ? entraAcceptedTenant with { DisplayName = entraAcceptedTenant.DisplayName ?? entraAuthenticationOptions.TenantDisplayName, Domain = entraAcceptedTenant.Domain ?? entraAuthenticationOptions.TenantDomain }
      : entraAcceptedTenant;
  }

  public static string Label([ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId, SiteSettings? siteSettings, EntraAuthenticationOptions entraAuthenticationOptions)
  {
    ArgumentNullException.ThrowIfNull(entraAuthenticationOptions);
    EntraAcceptedTenant entraAcceptedTenant = Describe(tenantId, siteSettings, entraAuthenticationOptions);
    return entraAcceptedTenant.DisplayName ?? entraAcceptedTenant.Domain ?? (tenantId == entraAuthenticationOptions.HomeTenantId ? "Home organization" : "Domain unknown");
  }

  public static async Task FillDomainAsync(EntraIdTokenClaims entraIdTokenClaims, ISiteSettingsStore siteSettingsStore,
    EntraTenantResolver entraTenantResolver, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(siteSettingsStore);
    ArgumentNullException.ThrowIfNull(entraTenantResolver);
    if (entraIdTokenClaims.AccountHint is not { } hint) return;
    int separator = hint.AsSpan().LastIndexOf('@');
    if (separator <= 0) return;

    SiteSettings? siteSettings = await siteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
    if (siteSettings?.EntraAcceptedTenants.Any(candidateEntraAcceptedTenant => candidateEntraAcceptedTenant.TenantId == entraIdTokenClaims.TenantId && candidateEntraAcceptedTenant.Domain is null) != true) return;

    EntraTenantLookupResult entraTenantLookupResult = await entraTenantResolver.ResolveAsync(hint[(separator + 1)..], cancellationToken).ConfigureAwait(false);
    if (entraTenantLookupResult.EntraTenantLookupOutcome != EntraTenantLookupOutcome.Found || entraTenantLookupResult.TenantId != entraIdTokenClaims.TenantId || entraTenantLookupResult.Domain is null) return;

    siteSettings.ReplaceEntraTenantAcceptance(siteSettings.EntraTenantAcceptanceMode,
      siteSettings.EntraAcceptedTenants.Select(candidateEntraAcceptedTenant => candidateEntraAcceptedTenant.TenantId == entraIdTokenClaims.TenantId ? candidateEntraAcceptedTenant with { Domain = entraTenantLookupResult.Domain } : candidateEntraAcceptedTenant));
    try
    {
      await siteSettingsStore.UpdateAsync(siteSettings, cancellationToken).ConfigureAwait(false);
    }
    catch (ConcurrencyConflictException)
    {
    }
  }
}
