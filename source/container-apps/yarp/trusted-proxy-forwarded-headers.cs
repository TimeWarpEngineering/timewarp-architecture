#region Purpose
// Applies X-Forwarded-Proto and X-Forwarded-Host on the YARP ingress only when the peer is a configured trusted proxy.
#endregion

#region Design
// "X-Forwarded": "Set" copies Request.Scheme and Request.Host downstream. The Caddy hop is plain
// http, so without this step Set replaces Caddy's https with http and link previews and mail
// permalinks leave as http. This middleware runs before MapReverseProxy, so the Set transform
// forwards the client-facing scheme and host. ForwardLimit is 1 (the closest hop only).
// KnownProxies and KnownIPNetworks come from the TrustedProxy section. When neither key is declared
// the ingress trusts loopback only (127.0.0.1 and ::1): Caddy on this machine connects to the pinned
// http endpoint. Declaring either key replaces that default, so a cluster can name its proxy CIDR
// without also trusting loopback. A declared key counts even when its array is empty: JSON stores []
// as a null-valued key that Exists() reports as absent, so ReadList checks the key itself. Both
// lists empty skips the middleware. The framework treats two empty
// allow-lists as trust-everyone; this ingress must not. An unparseable address or CIDR fails
// startup. X-Forwarded-For is not applied: Web.Server rate limiting reads Connection.RemoteIpAddress
// and does not consume that header. ASPNETCORE_FORWARDEDHEADERS_ENABLED is not used: it clears the
// allow-lists and does not honor X-Forwarded-Host.
// The type stays public because yarp-integration-tests calls UseTrustedProxyForwardedHeaders.
// CA1515 is opted out on this file for that caller.
#endregion

namespace TimeWarp.Architecture.Yarp.Server;

public static class TrustedProxyForwardedHeaders
{
  public const string SectionName = "TrustedProxy";

  public static void UseTrustedProxyForwardedHeaders(this WebApplication webApplication)
  {
    IConfiguration sectionConfiguration = webApplication.Configuration.GetSection(SectionName);
    string[]? configuredProxies = ReadList(sectionConfiguration, "KnownProxies");
    string[]? configuredNetworks = ReadList(sectionConfiguration, "KnownNetworks");

    List<IPAddress> proxies = [];
    List<System.Net.IPNetwork> networks = [];

    if (configuredProxies is null && configuredNetworks is null)
    {
      proxies.Add(IPAddress.Loopback);
      proxies.Add(IPAddress.IPv6Loopback);
    }
    else
    {
      foreach (string value in configuredProxies ?? [])
      {
        proxies.Add(ParseProxy(value));
      }

      foreach (string value in configuredNetworks ?? [])
      {
        networks.Add(ParseNetwork(value));
      }
    }

    if (proxies.Count == 0 && networks.Count == 0)
    {
      return;
    }

    ForwardedHeadersOptions forwardedHeadersOptions = new()
    {
      ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost,
      ForwardLimit = 1,
    };
    forwardedHeadersOptions.KnownProxies.Clear();
    forwardedHeadersOptions.KnownIPNetworks.Clear();
    foreach (IPAddress proxyIPAddress in proxies)
    {
      forwardedHeadersOptions.KnownProxies.Add(proxyIPAddress);
    }

    foreach (System.Net.IPNetwork ipNetwork in networks)
    {
      forwardedHeadersOptions.KnownIPNetworks.Add(ipNetwork);
    }

    webApplication.UseForwardedHeaders(forwardedHeadersOptions);
  }

  private static string[]? ReadList(IConfiguration sectionConfiguration, string key)
  {
    IConfigurationSection? listConfigurationSection = sectionConfiguration.GetChildren()
      .FirstOrDefault(childConfigurationSection => string.Equals(childConfigurationSection.Key, key, StringComparison.OrdinalIgnoreCase));
    if (listConfigurationSection is null)
    {
      return null;
    }

    if (!string.IsNullOrEmpty(listConfigurationSection.Value))
    {
      throw new InvalidOperationException($"TrustedProxy:{key} must be an array, not a single value.");
    }

    return [.. listConfigurationSection.GetChildren().Select(childConfigurationSection => childConfigurationSection.Value ?? string.Empty)];
  }

  private static IPAddress ParseProxy(string value)
  {
    if (string.IsNullOrWhiteSpace(value) || !IPAddress.TryParse(value.Trim(), out IPAddress? ipAddress))
    {
      throw new InvalidOperationException(
        $"TrustedProxy:KnownProxies value '{value}' is not an IP address.");
    }

    return ipAddress;
  }

  private static System.Net.IPNetwork ParseNetwork(string value)
  {
    if (string.IsNullOrWhiteSpace(value) || !System.Net.IPNetwork.TryParse(value.Trim(), out System.Net.IPNetwork ipNetwork))
    {
      throw new InvalidOperationException(
        $"TrustedProxy:KnownNetworks value '{value}' is not a CIDR network.");
    }

    return ipNetwork;
  }
}
