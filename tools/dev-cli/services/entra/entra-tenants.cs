#region Purpose
// Tenant line formatting, selection, merge, and id comparison for `dev entra`.
#endregion

#region Design
// Compile-included by tests/tools/dev-cli-tests — no Amuru/Terminal. Tenant lines prefer
// display name + default domain over bare GUIDs; domain-only resolved tenants still print
// the domain. SelectTenant matches id/domain/name and refuses ambiguous omitted choice
// (non-interactive CLI). Graph/az JSON readers live in EntraTenantJson; app lookup names and
// sign-in text live in EntraAppLookup. Secret key strings live on EntraSetup.
#endregion

namespace DevCli.Services;

internal static class EntraTenants
{
  internal static string FormatTenantLine(EntraTenant entraTenant)
  {
    bool hasName = !string.IsNullOrWhiteSpace(entraTenant.DisplayName);
    bool hasDomain = !string.IsNullOrWhiteSpace(entraTenant.DefaultDomain);
    if (!entraTenant.NameResolved || (!hasName && !hasDomain))
    {
      return $"{entraTenant.TenantId} (name unavailable)";
    }

    if (hasName && hasDomain)
    {
      return $"{entraTenant.DisplayName} ({entraTenant.DefaultDomain}) — {entraTenant.TenantId}";
    }

    if (hasName)
    {
      return $"{entraTenant.DisplayName} — {entraTenant.TenantId}";
    }

    return $"{entraTenant.DefaultDomain} — {entraTenant.TenantId}";
  }

  internal static string AzLoginTenantHint(string tenantId) =>
    $"az login --tenant {tenantId} --allow-no-subscriptions";

  internal static IReadOnlyList<string> CollectTenantIds(
    IEnumerable<string> first,
    IEnumerable<string> second)
  {
    List<string> collected = [];
    HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
    foreach (string id in first.Concat(second))
    {
      if (string.IsNullOrWhiteSpace(id))
      {
        continue;
      }

      string trimmed = id.Trim();
      if (seen.Add(trimmed))
      {
        collected.Add(trimmed);
      }
    }

    return collected;
  }

  internal static EntraTenant MergeTenant(EntraTenant existingEntraTenant, EntraTenant incomingEntraTenant)
  {
    string tenantId = existingEntraTenant.TenantId.Length > 0 ? existingEntraTenant.TenantId : incomingEntraTenant.TenantId;
    string? displayName = PreferResolved(existingEntraTenant.DisplayName, incomingEntraTenant.DisplayName, existingEntraTenant.NameResolved, incomingEntraTenant.NameResolved);
    string? defaultDomain = PreferResolved(existingEntraTenant.DefaultDomain, incomingEntraTenant.DefaultDomain, existingEntraTenant.NameResolved, incomingEntraTenant.NameResolved);
    bool nameResolved = existingEntraTenant.NameResolved || incomingEntraTenant.NameResolved;
    if (!nameResolved
      && (!string.IsNullOrWhiteSpace(displayName) || !string.IsNullOrWhiteSpace(defaultDomain)))
    {
      nameResolved = true;
    }

    return new EntraTenant(tenantId, displayName, defaultDomain, nameResolved);
  }

  internal static TenantSelection SelectTenant(IReadOnlyList<EntraTenant> tenants, string? tenantOption)
  {
    string? option = string.IsNullOrWhiteSpace(tenantOption) ? null : tenantOption.Trim();
    if (option is null)
    {
      if (tenants.Count == 0)
      {
        return new TenantSelection(TenantSelectionStatus.NoneVisible, null, tenants);
      }

      if (tenants.Count == 1)
      {
        return new TenantSelection(TenantSelectionStatus.Selected, tenants[0], tenants);
      }

      return new TenantSelection(TenantSelectionStatus.Ambiguous, null, tenants);
    }

    List<EntraTenant> matches = [];
    foreach (EntraTenant entraTenant in tenants)
    {
      if (MatchesTenant(entraTenant, option))
      {
        matches.Add(entraTenant);
      }
    }

    if (matches.Count == 0)
    {
      return new TenantSelection(TenantSelectionStatus.NotFound, null, tenants);
    }

    if (matches.Count == 1)
    {
      return new TenantSelection(TenantSelectionStatus.Selected, matches[0], matches);
    }

    return new TenantSelection(TenantSelectionStatus.Ambiguous, null, matches);
  }

  internal static bool TenantIdsEqual(string left, string right)
  {
    if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    if (Guid.TryParse(left, out Guid leftGuid) && Guid.TryParse(right, out Guid rightGuid))
    {
      return leftGuid == rightGuid;
    }

    return false;
  }

  private static bool MatchesTenant(EntraTenant entraTenant, string option)
  {
    if (TenantIdsEqual(entraTenant.TenantId, option))
    {
      return true;
    }

    if (!string.IsNullOrWhiteSpace(entraTenant.DefaultDomain)
      && string.Equals(entraTenant.DefaultDomain, option, StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    if (!string.IsNullOrWhiteSpace(entraTenant.DisplayName)
      && string.Equals(entraTenant.DisplayName, option, StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    return false;
  }

  private static string? PreferResolved(
    string? existing,
    string? incoming,
    bool existingResolved,
    bool incomingResolved)
  {
    if (existingResolved && !string.IsNullOrWhiteSpace(existing))
    {
      return existing;
    }

    if (incomingResolved && !string.IsNullOrWhiteSpace(incoming))
    {
      return incoming;
    }

    if (!string.IsNullOrWhiteSpace(existing))
    {
      return existing;
    }

    return string.IsNullOrWhiteSpace(incoming) ? null : incoming;
  }
}
