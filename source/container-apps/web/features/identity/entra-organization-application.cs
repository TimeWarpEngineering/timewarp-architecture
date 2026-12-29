#region Purpose
// Use the same organization label on linked credentials and on the merge confirmation.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public static class EntraOrganization
{
  public static string Label([ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId, SiteSettings? siteSettings, EntraAuthenticationOptions entraAuthenticationOptions)
  {
    ArgumentNullException.ThrowIfNull(entraAuthenticationOptions);
    EntraAcceptedTenant? entraAcceptedTenant = siteSettings?.EntraAcceptedTenants.FirstOrDefault(candidateEntraAcceptedTenant => candidateEntraAcceptedTenant.TenantId == tenantId);
    if (!string.IsNullOrWhiteSpace(entraAcceptedTenant?.DisplayName))
    {
      return entraAcceptedTenant.DisplayName;
    }

    if (!string.IsNullOrWhiteSpace(entraAcceptedTenant?.Domain))
    {
      return entraAcceptedTenant.Domain;
    }

    return tenantId == entraAuthenticationOptions.HomeTenantId ? "Home organization" : $"Organization ({tenantId:D})";
  }
}
