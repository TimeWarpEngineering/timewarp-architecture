#region Purpose
// App-registration lookup names and the sign-in/audience text printed by `dev entra setup`.
#endregion

#region Design
// AppLookupNames suffixes the default display name with the tenant domain and keeps the bare
// legacy name for reuse. Default display name lives on EntraSetup.
#endregion

namespace DevCli.Services;

internal static class EntraAppLookup
{
  internal const string PendingAppId = "<appId>";

  internal static async Task<string?> ReportAudienceAsync(
    ITerminal terminal, string appId, bool created, bool dryRun, Func<Task<string?>> readAudience)
  {
    bool planned = dryRun && appId == PendingAppId;
    string? audience = created || planned ? WorkAudience : await readAudience().ConfigureAwait(false);
    if (string.IsNullOrWhiteSpace(audience)) return null;

    terminal.WriteLine($"Registration {appId} {(planned ? "new registration target" : "supported account types")}: {audience}");
    return audience;
  }

  internal static string DefaultAppDisplayName(string? tenantDomain)
  {
    if (string.IsNullOrWhiteSpace(tenantDomain))
    {
      return EntraSetup.DefaultDisplayName;
    }

    return $"{EntraSetup.DefaultDisplayName} ({tenantDomain.Trim()})";
  }

  internal static IReadOnlyList<string> AppLookupNames(string? explicitName, string? tenantDomain)
  {
    if (!string.IsNullOrWhiteSpace(explicitName))
    {
      return [explicitName.Trim()];
    }

    string preferred = DefaultAppDisplayName(tenantDomain);
    if (string.Equals(preferred, EntraSetup.DefaultDisplayName, StringComparison.Ordinal))
    {
      return [EntraSetup.DefaultDisplayName];
    }

    return [preferred, EntraSetup.DefaultDisplayName];
  }

  internal static void ResolveExistingApp(
    IReadOnlyList<string> preferredIds,
    IReadOnlyList<string> legacyIds,
    out string? appId,
    out bool ambiguous)
  {
    if (preferredIds.Count == 1)
    {
      appId = preferredIds[0];
      ambiguous = false;
      return;
    }

    if (preferredIds.Count > 1)
    {
      appId = null;
      ambiguous = true;
      return;
    }

    if (legacyIds.Count == 1)
    {
      appId = legacyIds[0];
      ambiguous = false;
      return;
    }

    if (legacyIds.Count > 1)
    {
      appId = null;
      ambiguous = true;
      return;
    }

    appId = null;
    ambiguous = false;
  }

  internal static bool PublicOriginMissingFromRedirectUris(
    string? publicOrigin,
    IReadOnlyList<string> redirectUris)
  {
    if (string.IsNullOrWhiteSpace(publicOrigin))
    {
      return false;
    }

    string origin = publicOrigin.Trim().TrimEnd('/');
    foreach (string uri in redirectUris)
    {
      if (uri.StartsWith(origin, StringComparison.OrdinalIgnoreCase))
      {
        return false;
      }
    }

    return true;
  }

  internal const string WorkAudience = "AzureADMultipleOrgs";

  internal static bool Approved(string? answer) =>
    string.Equals(answer?.Trim(), "yes", StringComparison.OrdinalIgnoreCase);

  internal static string MultiTenantAcceptanceNote() =>
    "For other organizations, confirm AzureADMultipleOrgs on /Admin/Authentication and save the accepted organizations there. Keep TenantId set to the home GUID.";
}
