#region Purpose
// Builds the SSRF-safe SocketsHttpHandler used for UI-configured chat-target HTTP.
#endregion

#region Design
// AllowAutoRedirect is false so an external host cannot bounce the server onto an internal URL.
// ConnectCallback resolves the host, skips blocked addresses, and connects to a validated IP so a
// later DNS answer cannot rebind the socket. The thrown blocked exception uses BlockedMessage only.
// HttpClientName: Named client for the save-time probe and for Site and User chat completions.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal static class ChatTargetOutbound
{
  public const string HttpClientName = "chat-target-outbound";

  internal static SocketsHttpHandler CreateHandler() =>
    new()
    {
      AllowAutoRedirect = false,
      ConnectCallback = static (socketsHttpConnectionContext, cancellationToken) =>
        ConnectAsync(socketsHttpConnectionContext.DnsEndPoint, cancellationToken)
    };

  internal static async ValueTask<Stream> ConnectAsync(DnsEndPoint dnsEndPoint, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(dnsEndPoint);
    IPAddress[] ipAddresses = await ResolveAsync(dnsEndPoint.Host, cancellationToken).ConfigureAwait(false);
    bool sawPublic = false;
    foreach (IPAddress ipAddress in ipAddresses)
    {
      if (ChatTargetOutboundAddress.IsBlocked(ipAddress))
      {
        continue;
      }

      sawPublic = true;
      IPAddress connectIPAddress = ipAddress.IsIPv4MappedToIPv6 ? ipAddress.MapToIPv4() : ipAddress;
      Socket? socket = new(connectIPAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
      try
      {
        await socket.ConnectAsync(new IPEndPoint(connectIPAddress, dnsEndPoint.Port), cancellationToken).ConfigureAwait(false);
        NetworkStream networkStream = new(socket, ownsSocket: true);
        socket = null;
        return networkStream;
      }
      catch (Exception exception) when (exception is not OperationCanceledException)
      {
        continue;
      }
      finally
      {
        socket?.Dispose();
      }
    }

    if (!sawPublic)
    {
      throw new ChatTargetOutboundBlockedException();
    }

    throw new HttpRequestException(UserChatTargetProblems.ProviderUnreachable().Detail);
  }

  private static async Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken)
  {
    if (IPAddress.TryParse(host, out IPAddress? parsedIpAddress))
    {
      return [parsedIpAddress];
    }

    return await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
  }
}
