#region Purpose
// Share offline passkey domain and origin validation across deployment and web startup.
#endregion

#region Design
// The embedded Mozilla Public Suffix List includes private hosting services. A candidate
// is itself a suffix if it matches a literal or one-label wildcard without an exception.
// Refresh public-suffix-list.dat from https://publicsuffix.org/list/public_suffix_list.dat.
// An unrelated host must appear explicitly in the exact origin list. Require a native
// sign-in address too, for browsers that cannot make Related Origin Requests.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal static class PasskeyDomain
{
  private static readonly HashSet<string> Suffixes = LoadSuffixes();

  private static HashSet<string> LoadSuffixes()
  {
    using var streamReader = new StreamReader(typeof(PasskeyDomain).Assembly.GetManifestResourceStream("public_suffix_list.dat")!);
    var suffixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
      "azurecontainerapps.io", "*.azurecontainerapps.io", "cloudapp.azure.com", "*.cloudapp.azure.com"
    };
    var idnMapping = new System.Globalization.IdnMapping();
    while (streamReader.ReadLine() is { } line)
    {
      if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal)) continue;
      string domain = line.TrimStart('!', '*', '.');
      suffixes.Add(line[..^domain.Length] + idnMapping.GetAscii(domain));
    }

    return suffixes;
  }

  internal static bool IsValid(string host)
  {
    if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)) return true;
    int dot = host.IndexOf('.', StringComparison.Ordinal);
    return dot > 0 && host.Length <= 253 && Uri.CheckHostName(host) == UriHostNameType.Dns
      && host.Split('.').All(label => label.Length is > 0 and <= 63 && label[0] != '-' && label[^1] != '-'
        && label.All(character => char.IsAsciiLetterOrDigit(character) || character == '-'))
      && !Suffixes.Contains(host)
      && (!Suffixes.Contains("*" + host[dot..]) || Suffixes.Contains("!" + host));
  }

  internal static bool IsNative(string host, string rpId) =>
    host.Equals(rpId, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + rpId, StringComparison.OrdinalIgnoreCase);

  internal static string[] Origins(string host, string origins) =>
    origins.Length == 0 ? ["https://" + host.ToLowerInvariant()] : origins.Split(',', StringSplitOptions.TrimEntries);

  internal static string? Problem(string? host, string rpId, string origins)
  {
    if (string.IsNullOrEmpty(host) || !IsValid(host) || !IsValid(rpId) || rpId.Any(char.IsAsciiLetterUpper)
      || host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || rpId == "localhost")
    {
      return "Set passkey-rp-host and a lowercase passkey-rp-id to DNS names below a public suffix.";
    }

    bool coversHost = false;
    bool hasNativeOrigin = false;
    foreach (string origin in Origins(host, origins))
    {
      if (!Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps
        || !IsValid(uri.Host) || uri.Host == "localhost" || origin != uri.GetLeftPart(UriPartial.Authority)
        || uri.UserInfo.Length != 0)
      {
        return "Each passkey origin must be an exact HTTPS origin without credentials, path, query or fragment.";
      }

      coversHost |= uri.Host.Equals(host, StringComparison.OrdinalIgnoreCase);
      hasNativeOrigin |= IsNative(uri.Host, rpId);
    }

    return coversHost && hasNativeOrigin ? null
      : "List both the public host and an original sign-in address under the RP ID in passkey-origins.";
  }
}
