#region Purpose
// Shared by the AppHost and dev deploy so the certificate created before deployment is the one Bicep binds.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal static class AcaHost
{
  internal static string? Parse(string? value, string parameter = "passkey-rp-host")
  {
    if (string.IsNullOrWhiteSpace(value)) return null;

    string host = value.Trim().ToLowerInvariant();
    if (host.Length > 253 || Uri.CheckHostName(host) != UriHostNameType.Dns
      || host.Count(character => character == '.') < 2
      || host.Split('.').Any(label => label.Length is 0 or > 63 || label[0] == '-' || label[^1] == '-'
        || label.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-')))
    {
      throw new ArgumentException($"Parameters:{parameter} rejects '{host}'. ACA deploys support only bare DNS subdomains such as app.example.com.", nameof(value));
    }

    return host;
  }

  internal static string[] CustomHosts(string host, string origins) =>
    [.. PasskeyDomain.Origins(host, origins).Select(OriginHost)
      .Prepend(host)
      .Where(name => !name.EndsWith(".azurecontainerapps.io", StringComparison.OrdinalIgnoreCase))
      .Distinct(StringComparer.OrdinalIgnoreCase)];

  private static string OriginHost(string origin)
  {
    if (!Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps || uri.Host.Length == 0)
    {
      throw new ArgumentException("Parameters:passkey-origins requires HTTPS origins.", nameof(origin));
    }

    return Parse(uri.Host, "passkey-origins")!;
  }

  internal static string CertificateName(string host) =>
    "managed-" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(host)))[..24];
}
