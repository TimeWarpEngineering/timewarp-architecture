#region Purpose
// Parse `dotnet user-secrets list` output and pick the obsolete sign-in policy keys to remove.
#endregion

#region Design
// Obsolete keys are every SignInOptions:* entry plus Authentication:Entra:AllowBootstrap and
// Authentication:Entra:ReseedSiteSettings. Setup removes them so the web server boots.
// Key constants live on EntraSetup.
#endregion

namespace DevCli.Services;

internal static class EntraUserSecrets
{
  internal static Dictionary<string, string> ParseUserSecretsList(string stdout)
  {
    Dictionary<string, string> secrets = new(StringComparer.OrdinalIgnoreCase);
    if (string.IsNullOrWhiteSpace(stdout))
    {
      return secrets;
    }

    foreach (string line in stdout.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
    {
      int separator = line.IndexOf(" = ", StringComparison.Ordinal);
      if (separator <= 0)
      {
        continue;
      }

      string key = line[..separator].Trim();
      string value = line[(separator + 3)..];
      if (key.Length == 0)
      {
        continue;
      }

      secrets[key] = value;
    }

    return secrets;
  }

  internal static bool IsObsoleteKey(string key)
  {
    return key.StartsWith(EntraSetup.ObsoleteSignInOptionsPrefix, StringComparison.OrdinalIgnoreCase)
      || string.Equals(key, EntraSetup.ObsoleteAllowBootstrapKey, StringComparison.OrdinalIgnoreCase)
      || string.Equals(key, EntraSetup.ObsoleteReseedSiteSettingsKey, StringComparison.OrdinalIgnoreCase);
  }

  internal static IReadOnlyList<string> ObsoleteKeysToRemove(IReadOnlyDictionary<string, string> secrets)
  {
    List<string> keys = [.. secrets.Keys.Where(IsObsoleteKey)];
    keys.Sort(StringComparer.Ordinal);
    return keys;
  }

  internal static bool HasClientSecret(IReadOnlyDictionary<string, string> secrets)
  {
    return secrets.TryGetValue(EntraSetup.ClientSecretKey, out string? value)
      && !string.IsNullOrWhiteSpace(value);
  }
}
