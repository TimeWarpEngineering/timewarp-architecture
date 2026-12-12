#region Purpose
// Registers and builds the SSRF-safe HttpClient used for UI-configured chat-target HTTP.
#endregion

#region Design
// AllowAutoRedirect is false so an external host cannot bounce the server onto an internal URL.
// UseProxy is false: with HTTP_PROXY, HTTPS_PROXY, or ALL_PROXY set, ConnectCallback would check
// the proxy and the proxy would dial the target, so the guard would not see the target address.
// ConnectCallback resolves the host, skips blocked addresses, and connects to a validated IP so a
// later DNS answer cannot rebind the socket. The socket sets NoDelay as the default connect does.
// The thrown blocked exception uses BlockedMessage only.
// Register removes the handlers AddServiceDefaults adds through ConfigureHttpClientDefaults. The
// standard resilience handler's 10 second attempt and 30 second total timeouts would cut off a slow
// completion and resend the POST on top of the OpenAI pipeline's own retries. Service discovery
// could rewrite the host to a configured internal service. Both are matched by type name, and
// HttpClient.Timeout is Infinite so the probe budget and the OpenAI NetworkTimeout are the deadlines.
// HttpClientName: Named client for the save-time probe and for Site and User chat completions.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal static class ChatTargetOutbound
{
  public const string HttpClientName = "chat-target-outbound";

  internal static void Register(IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    serviceCollection
      .AddHttpClient(HttpClientName, static httpClient => httpClient.Timeout = Timeout.InfiniteTimeSpan)
      .ConfigurePrimaryHttpMessageHandler(static () => CreateHandler())
      .ConfigureAdditionalHttpMessageHandlers(static (delegatingHandlers, _) => RemoveHostDefaultHandlers(delegatingHandlers));
  }

  internal static SocketsHttpHandler CreateHandler() =>
    new()
    {
      AllowAutoRedirect = false,
      UseProxy = false,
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
      Socket? socket = new(connectIPAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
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

  internal static bool IsHostDefaultHandler(DelegatingHandler delegatingHandler)
  {
    ArgumentNullException.ThrowIfNull(delegatingHandler);
    for (Type? type = delegatingHandler.GetType(); type is not null; type = type.BaseType)
    {
      if ((type.Name == "ResilienceHandler" && type.Namespace == "Microsoft.Extensions.Http.Resilience")
        || (type.Name == "ResolvingHttpDelegatingHandler" && type.Namespace == "Microsoft.Extensions.ServiceDiscovery.Http"))
      {
        return true;
      }
    }

    return false;
  }

  private static void RemoveHostDefaultHandlers(IList<DelegatingHandler> delegatingHandlers)
  {
    for (int index = delegatingHandlers.Count - 1; index >= 0; index--)
    {
      if (IsHostDefaultHandler(delegatingHandlers[index]))
      {
        delegatingHandlers.RemoveAt(index);
      }
    }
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
