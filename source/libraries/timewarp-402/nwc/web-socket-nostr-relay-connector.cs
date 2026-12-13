#region Purpose
// INostrRelayConnector over ClientWebSocket: one socket per NWC call, text frames reassembled into messages.
#endregion

#region Design
// A message larger than MaxMessageBytes ends the session (a relay cannot make the server buffer
// without bound). Close frames and a socket that is no longer open read as null. Dispose sends a
// best-effort close and never throws, since the caller is already done with the relay.
#endregion

namespace TimeWarp.X402;

public sealed class WebSocketNostrRelayConnector : INostrRelayConnector
{
  public const int MaxMessageBytes = 512 * 1024;

  public async Task<INostrRelaySession> ConnectAsync(Uri relayUri, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(relayUri);
    ClientWebSocket clientWebSocket = new();
    try
    {
      await clientWebSocket.ConnectAsync(relayUri, cancellationToken).ConfigureAwait(false);
      return new WebSocketNostrRelaySession(clientWebSocket);
    }
    catch
    {
      clientWebSocket.Dispose();
      throw;
    }
  }

  private sealed class WebSocketNostrRelaySession : INostrRelaySession
  {
    private readonly ClientWebSocket ClientWebSocket;

    public WebSocketNostrRelaySession(ClientWebSocket clientWebSocket)
    {
      ClientWebSocket = clientWebSocket;
    }

    public Task SendAsync(string message, CancellationToken cancellationToken = default) =>
      ClientWebSocket.SendAsync(Encoding.UTF8.GetBytes(message), WebSocketMessageType.Text, endOfMessage: true, cancellationToken);

    public async Task<string?> ReceiveAsync(CancellationToken cancellationToken = default)
    {
      byte[] buffer = new byte[16 * 1024];
      System.Buffers.ArrayBufferWriter<byte> arrayBufferWriter = new();
      while (ClientWebSocket.State == WebSocketState.Open)
      {
        WebSocketReceiveResult webSocketReceiveResult = await ClientWebSocket.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
        if (webSocketReceiveResult.MessageType == WebSocketMessageType.Close)
        {
          return null;
        }

        buffer.AsSpan(0, webSocketReceiveResult.Count).CopyTo(arrayBufferWriter.GetSpan(webSocketReceiveResult.Count));
        arrayBufferWriter.Advance(webSocketReceiveResult.Count);
        if (arrayBufferWriter.WrittenCount > MaxMessageBytes)
        {
          return null;
        }

        if (webSocketReceiveResult.EndOfMessage)
        {
          return webSocketReceiveResult.MessageType == WebSocketMessageType.Text
            ? Encoding.UTF8.GetString(arrayBufferWriter.WrittenSpan)
            : string.Empty;
        }
      }

      return null;
    }

    public async ValueTask DisposeAsync()
    {
      try
      {
        if (ClientWebSocket.State == WebSocketState.Open)
        {
          using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(2));
          await ClientWebSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellationTokenSource.Token).ConfigureAwait(false);
        }
      }
      catch (WebSocketException)
      {
      }
      catch (OperationCanceledException)
      {
      }
      finally
      {
        ClientWebSocket.Dispose();
      }
    }
  }
}
