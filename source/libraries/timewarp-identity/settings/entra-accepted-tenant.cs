#region Purpose
// One accepted Entra tenant: the tid to match at sign-in, plus the domain an admin looked up.
#endregion

#region Design
// A pasted GUID has no domain. A domain lookup stores both. Duplicates are keyed by tenant id
// in EntraTenantIds.TryNormalize, which also owns domain shape. This record does not validate:
// callers pass raw input through TryNormalize so an empty GUID or a bad domain is a result,
// not a constructor throw.
// The OpenAPI schema description is the Description attribute.
#endregion

namespace TimeWarp.Identity;

[System.ComponentModel.Description("An accepted Entra tenant id and the optional primary domain it was resolved from.")]
public sealed record EntraAcceptedTenant([ExternalId("Microsoft Entra mints the tenant id.")] Guid TenantId, string? Domain)
{
  public string? DisplayName { get; init; }

  public static EntraAcceptedTenant IdOnly([ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId) => new(tenantId, null);
}
