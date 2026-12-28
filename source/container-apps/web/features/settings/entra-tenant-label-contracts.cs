#region Purpose
// Host-free helpers: the admin route and home-tenant id parsing for Admin/Authentication.
#endregion

#region Design
// TryParseTenantId is the same GUID test the server uses for the home tenant
// (EntraAuthenticationOptions.ParseHomeTenantId): trimmed, non-empty GUID. AdminPageRoute is where
// every sign-in policy is edited; configuration holds wiring only, so there is nothing to
// reconcile between the two.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

public static class EntraTenantLabel
{
  public const string AdminPageRoute = "/Admin/Authentication";

  public static bool TryParseTenantId(string? value, [ExternalId("Microsoft Entra mints the tenant id.")] out Guid tenantId)
  {
    tenantId = Guid.Empty;
    if (string.IsNullOrWhiteSpace(value))
    {
      return false;
    }

    return Guid.TryParse(value.Trim(), out tenantId) && tenantId != Guid.Empty;
  }
}
