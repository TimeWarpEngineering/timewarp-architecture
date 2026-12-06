#region Purpose
// Host-free helpers: the app-registration tenant label and the home-tenant row for Admin/Authentication.
#endregion

#region Design
// FormatTenantLabel is the read-only "App registration tenant" line:
// `{DisplayName} ({Domain}) — {GUID}` when name and domain are known, otherwise the bare GUID (or
// the raw TenantId string when it is not a GUID, such as organizations or common).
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

  public static string FormatTenantLabel(string? displayName, string? domain, string? tenantId)
  {
    string? guidText = TryParseTenantId(tenantId, out Guid parsed) ? parsed.ToString("D") : null;
    string? name = NullIfWhiteSpace(displayName);
    string? tenantDomain = NullIfWhiteSpace(domain);

    if (name is not null && tenantDomain is not null && guidText is not null)
    {
      return $"{name} ({tenantDomain}) — {guidText}";
    }

    if (name is not null && guidText is not null)
    {
      return $"{name} — {guidText}";
    }

    if (tenantDomain is not null && guidText is not null)
    {
      return $"{tenantDomain} — {guidText}";
    }

    if (guidText is not null)
    {
      return guidText;
    }

    string? raw = NullIfWhiteSpace(tenantId);
    return raw ?? "(not set)";
  }

  private static string? NullIfWhiteSpace(string? value) =>
    string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
