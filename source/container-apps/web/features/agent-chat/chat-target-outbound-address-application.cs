#region Purpose
// Classifies resolved IP addresses for UI-configured chat-target outbound calls and names the blocked-target problem.
#endregion

#region Design
// Site and user targets, and the save-time probe, must not dial loopback, RFC 1918, CGNAT, link-local
// or cloud metadata, IPv6 ULA, unspecified, multicast, broadcast, or the IPv4-mapped IPv6 form of
// any of those. Host-tier configuration does not use this classifier. IsBlocked maps IPv4-mapped
// IPv6 to IPv4 first so ::ffff:127.0.0.1 is loopback. Reserved 240.0.0.0/4 is blocked. IPv6 forms
// that carry an IPv4 address are blocked whole, not classified by the embedded address: NAT64
// 64:ff9b::/96 and 64:ff9b:1::/48, 6to4 2002::/16, Teredo 2001::/32, and IPv4-compatible ::/96.
// Behind a NAT64 gateway 64:ff9b::a9fe:a9fe reaches the metadata IP, and no public chat provider is
// reachable only through one of these. The exception message is the same sentence
// the problem details use; it never includes an address.
// BlockedMessage: Shown when a UI-configured endpoint is not a public HTTPS target.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class ChatTargetOutboundAddress
{
  public const string BlockedMessage = "The endpoint is not a public HTTPS address.";

  private static readonly IPNetwork UnspecifiedV4IPNetwork = IPNetwork.Parse("0.0.0.0/8");

  private static readonly IPNetwork Private10IPNetwork = IPNetwork.Parse("10.0.0.0/8");

  private static readonly IPNetwork CarrierGradeNatIPNetwork = IPNetwork.Parse("100.64.0.0/10");

  private static readonly IPNetwork LoopbackV4IPNetwork = IPNetwork.Parse("127.0.0.0/8");

  private static readonly IPNetwork LinkLocalV4IPNetwork = IPNetwork.Parse("169.254.0.0/16");

  private static readonly IPNetwork Private172IPNetwork = IPNetwork.Parse("172.16.0.0/12");

  private static readonly IPNetwork Private192IPNetwork = IPNetwork.Parse("192.168.0.0/16");

  private static readonly IPNetwork MulticastV4IPNetwork = IPNetwork.Parse("224.0.0.0/4");

  private static readonly IPNetwork ReservedV4IPNetwork = IPNetwork.Parse("240.0.0.0/4");

  private static readonly IPNetwork[] EmbeddedV4IPv6IPNetworks =
  [
    IPNetwork.Parse("::/96"),
    IPNetwork.Parse("64:ff9b::/96"),
    IPNetwork.Parse("64:ff9b:1::/48"),
    IPNetwork.Parse("2001::/32"),
    IPNetwork.Parse("2002::/16"),
  ];

  public static bool IsBlocked(IPAddress ipAddress)
  {
    ArgumentNullException.ThrowIfNull(ipAddress);
    IPAddress candidateIPAddress = ipAddress.IsIPv4MappedToIPv6 ? ipAddress.MapToIPv4() : ipAddress;
    if (IPAddress.IsLoopback(candidateIPAddress)
      || candidateIPAddress.Equals(IPAddress.Any)
      || candidateIPAddress.Equals(IPAddress.IPv6Any)
      || candidateIPAddress.Equals(IPAddress.Broadcast)
      || candidateIPAddress.IsIPv6Multicast
      || candidateIPAddress.IsIPv6LinkLocal
      || candidateIPAddress.IsIPv6SiteLocal
      || candidateIPAddress.IsIPv6UniqueLocal)
    {
      return true;
    }

    if (candidateIPAddress.AddressFamily == AddressFamily.InterNetworkV6)
    {
      foreach (IPNetwork embeddedV4IPv6IPNetwork in EmbeddedV4IPv6IPNetworks)
      {
        if (embeddedV4IPv6IPNetwork.Contains(candidateIPAddress))
        {
          return true;
        }
      }

      return false;
    }

    if (candidateIPAddress.AddressFamily != AddressFamily.InterNetwork)
    {
      return false;
    }

    return UnspecifiedV4IPNetwork.Contains(candidateIPAddress)
      || Private10IPNetwork.Contains(candidateIPAddress)
      || CarrierGradeNatIPNetwork.Contains(candidateIPAddress)
      || LoopbackV4IPNetwork.Contains(candidateIPAddress)
      || LinkLocalV4IPNetwork.Contains(candidateIPAddress)
      || Private172IPNetwork.Contains(candidateIPAddress)
      || Private192IPNetwork.Contains(candidateIPAddress)
      || MulticastV4IPNetwork.Contains(candidateIPAddress)
      || ReservedV4IPNetwork.Contains(candidateIPAddress);
  }

  public static bool IsBlockedException(Exception exception)
  {
    ArgumentNullException.ThrowIfNull(exception);
    for (Exception? currentException = exception; currentException is not null; currentException = currentException.InnerException)
    {
      if (currentException is ChatTargetOutboundBlockedException)
      {
        return true;
      }
    }

    return false;
  }
}
