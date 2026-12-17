#region Purpose
// The hosts this process has refused a passkey ceremony on, kept in memory so Admin → Setup can name them.
#endregion

#region Design
// Task 629. The site learns "reached at host X" from requests: PasskeyRelyingPartySelector calls
// Refused when a ceremony's public host is not an allowed passkey host, and Allowed when a
// ceremony's host is selected, which drops that host. Admin → Setup reads RefusedHosts through
// AuthenticationWiring and shows one not-dismissable row while the list is not empty.
// Memory for the process lifetime is enough: the allowlist is configuration, and changing it means
// a restart, which also empties this list. Nothing here needs a table.
// The host is request input (Host or X-Forwarded-Host), so the list is capped at Capacity distinct
// hosts and later ones are dropped: a client sending forged hosts cannot grow the process's
// memory. Hosts are stored lower-case (DNS names are case-insensitive) in first-seen order.
// Only an administrator sees the list, on Admin → Setup; no anonymous response carries it.
// Lives in Abstractions (outside SliceRoot) because both the identity slice (writer) and the
// settings slice (reader) use it, and it carries no identity types.
#endregion

namespace TimeWarp.Architecture.Abstractions;

public sealed class PasskeyHostSightings
{
  public const int Capacity = 8;

  private readonly Lock HostsLock = new();
  private readonly List<string> Hosts = [];

  public IReadOnlyList<string> RefusedHosts
  {
    get
    {
      lock (HostsLock)
      {
        return [.. Hosts];
      }
    }
  }

  public void Refused(string? host)
  {
    if (string.IsNullOrWhiteSpace(host))
    {
      return;
    }

    string normalizedHost = host.Trim().ToLowerInvariant();
    lock (HostsLock)
    {
      if (Hosts.Count < Capacity && !Hosts.Contains(normalizedHost, StringComparer.Ordinal))
      {
        Hosts.Add(normalizedHost);
      }
    }
  }

  public void Allowed(string? host)
  {
    if (string.IsNullOrWhiteSpace(host))
    {
      return;
    }

    string normalizedHost = host.Trim().ToLowerInvariant();
    lock (HostsLock)
    {
      Hosts.Remove(normalizedHost);
    }
  }
}
