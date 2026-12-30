#region Purpose
// Normalize, parse, and JSON-encode the site-settings accepted Entra tenant list.
#endregion

#region Design
// One list shape for the aggregate, the settings validator, and the jsonb column: entries of
// tenant id plus optional domain and display name. Empty Guid is refused.
// Duplicates collapse by tenant id and retain the first nonblank name.
// Two different non-null domains for the same id are refused. A null domain loses to a
// non-null one. Domains are trimmed and lowercased. Order is sorted by tenant id so snapshots
// compare. Whitespace domain becomes null. A domain must be at most 253 characters, at least
// two DNS labels, each label 1-63 characters of [a-z0-9-] with no leading or trailing hyphen.
// Punycode (xn--) is a normal label. Colon, slash, at-sign, and space are refused.
// JSON is a camelCase array of { tenantId, domain, displayName } via EntraTenantJsonContext
// (JsonSerializerDefaults.Web), including a null domain. There is no reader for the old GUID
// array. FromJson returns an empty list for that shape or unreadable JSON. Consumers
// is the Microsoft Account personal tenant. Policy does not
// special-case it. TryParse still returns GUIDs for a hand-entered list; each id is stored
// with a null domain.
#endregion

namespace TimeWarp.Identity;

public static class EntraTenantIds
{
  public const int MaxAcceptedCount = 32;

  public const int MaxDomainLength = 253;

  public static readonly Guid Consumers = Guid.Parse("9188040d-6c67-4c5b-b112-36a304b66dad");

  public static bool NeedsWorkAccounts(EntraTenantAcceptanceMode entraTenantAcceptanceMode, IEnumerable<EntraAcceptedTenant> tenants,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId)
  {
    ArgumentNullException.ThrowIfNull(tenants);
    return entraTenantAcceptanceMode == EntraTenantAcceptanceMode.Any || tenants.Any(entraAcceptedTenant => entraAcceptedTenant.TenantId != homeTenantId);
  }

  public static bool TryNormalize(
    IEnumerable<EntraAcceptedTenant>? tenants,
    out IReadOnlyList<EntraAcceptedTenant> normalized,
    out string? error)
  {
    normalized = [];
    error = null;
    if (tenants is null)
    {
      return true;
    }

    Dictionary<Guid, EntraAcceptedTenant> byId = [];
    foreach (EntraAcceptedTenant? entraAcceptedTenant in tenants)
    {
      if (entraAcceptedTenant is null || entraAcceptedTenant.TenantId == Guid.Empty)
      {
        error = "Accepted tenant ids must be non-empty GUIDs.";
        normalized = [];
        return false;
      }

      if (!TryNormalizeDomain(entraAcceptedTenant.Domain, out string? domain))
      {
        error = $"'{entraAcceptedTenant.Domain?.Trim()}' is not a domain name.";
        normalized = [];
        return false;
      }

      string? name = string.IsNullOrWhiteSpace(entraAcceptedTenant.DisplayName) ? null : entraAcceptedTenant.DisplayName.Trim();
      if (byId.TryGetValue(entraAcceptedTenant.TenantId, out EntraAcceptedTenant? existingEntraAcceptedTenant))
      {
        if (existingEntraAcceptedTenant.Domain is not null
          && domain is not null
          && !string.Equals(existingEntraAcceptedTenant.Domain, domain, StringComparison.Ordinal))
        {
          error = $"Tenant {entraAcceptedTenant.TenantId:D} is listed with more than one domain.";
          normalized = [];
          return false;
        }

        byId[entraAcceptedTenant.TenantId] = existingEntraAcceptedTenant with
        {
          Domain = existingEntraAcceptedTenant.Domain ?? domain,
          DisplayName = existingEntraAcceptedTenant.DisplayName ?? name
        };
      }
      else
      {
        byId[entraAcceptedTenant.TenantId] = entraAcceptedTenant with { Domain = domain, DisplayName = name };
      }
    }

    if (byId.Count > MaxAcceptedCount)
    {
      error = $"At most {MaxAcceptedCount} accepted tenant ids.";
      normalized = [];
      return false;
    }

    List<EntraAcceptedTenant> sorted = [.. byId.Values];
    sorted.Sort(static (leftEntraAcceptedTenant, rightEntraAcceptedTenant) => leftEntraAcceptedTenant.TenantId.CompareTo(rightEntraAcceptedTenant.TenantId));
    normalized = sorted;
    return true;
  }

  public static bool TryNormalizeDomain(string? domain, out string? normalized)
  {
    normalized = null;
    if (string.IsNullOrWhiteSpace(domain))
    {
      return true;
    }

    string trimmed = domain.Trim().ToLowerInvariant();
    if (trimmed.Length > MaxDomainLength || !IsDomainName(trimmed))
    {
      return false;
    }

    normalized = trimmed;
    return true;
  }

  public static bool TryParse(string? text, [ExternalId("Microsoft Entra mints the tenant ids.")] out IReadOnlyList<Guid> tenantIds, out string? error)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      tenantIds = [];
      error = null;
      return true;
    }

    List<EntraAcceptedTenant> parsed = [];
    string[] tokens = text.Split(
      [',', ';', '\n', '\r', '\t', ' '],
      StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    foreach (string token in tokens)
    {
      if (!Guid.TryParse(token, out Guid tenantId))
      {
        tenantIds = [];
        error = $"'{token}' is not a tenant id.";
        return false;
      }

      parsed.Add(EntraAcceptedTenant.IdOnly(tenantId));
    }

    if (!TryNormalize(parsed, out IReadOnlyList<EntraAcceptedTenant> normalized, out error))
    {
      tenantIds = [];
      return false;
    }

    tenantIds = normalized.Select(static entraAcceptedTenant => entraAcceptedTenant.TenantId).ToArray();
    return true;
  }

  public static string ToJson(IReadOnlyList<EntraAcceptedTenant>? tenants)
  {
    List<EntraAcceptedTenant> entries = tenants is List<EntraAcceptedTenant> list ? list : [.. tenants ?? []];
    return JsonSerializer.Serialize(entries, EntraTenantJsonContext.Default.ListEntraAcceptedTenant);
  }

  public static IReadOnlyList<EntraAcceptedTenant> FromJson(string? json)
  {
    if (string.IsNullOrWhiteSpace(json))
    {
      return [];
    }

    try
    {
      List<EntraAcceptedTenant>? parsed = JsonSerializer.Deserialize(
        json,
        EntraTenantJsonContext.Default.ListEntraAcceptedTenant);
      if (parsed is null || !TryNormalize(parsed, out IReadOnlyList<EntraAcceptedTenant> normalized, out _))
      {
        return [];
      }

      return normalized;
    }
    catch (JsonException)
    {
      return [];
    }
  }

  private static bool IsDomainName(string domain)
  {
    foreach (char character in domain)
    {
      if (character is ':' or '/' or '@' or ' ')
      {
        return false;
      }
    }

    string[] labels = domain.Split('.');
    if (labels.Length < 2)
    {
      return false;
    }

    foreach (string label in labels)
    {
      if (label.Length is < 1 or > 63 || label[0] == '-' || label[^1] == '-')
      {
        return false;
      }

      foreach (char character in label)
      {
        bool allowed = character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
        if (!allowed)
        {
          return false;
        }
      }
    }

    return true;
  }
}
