#region Purpose
// Shared by the AppHost and dev deploy so the certificate created before deployment is the one Bicep binds.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal static class AcaHost
{
  internal static string? Parse(string? value)
  {
    if (string.IsNullOrWhiteSpace(value)) return null;

    string host = value.Trim().ToLowerInvariant();
    if (host.Length > 253 || Uri.CheckHostName(host) != UriHostNameType.Dns
      || host.Count(character => character == '.') < 2
      || host.Split('.').Any(label => label.Length is 0 or > 63 || label[0] == '-' || label[^1] == '-'
        || label.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-')))
    {
      throw new ArgumentException("Parameters:passkey-rp-host must be a bare DNS subdomain such as app.example.com.", nameof(value));
    }

    return host;
  }

  internal static string[] CustomHosts(string host, string origins) =>
    [.. PasskeyDomain.Origins(host, origins).Select(origin => Parse(new Uri(origin).Host)!)
      .Prepend(host).Distinct(StringComparer.OrdinalIgnoreCase)];

  internal static string CertificateName(string host) =>
    "managed-" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(host)))[..24];
}
