#region Purpose
// Port for a Nostr relay connection: open one, send text frames, and read text frames until it closes.
#endregion

#region Design
// NwcClient speaks NIP-01 JSON arrays over this seam, so tests swap in a fake wallet that reads
// the request event and answers with a signed, encrypted response, and CI never reaches a live
// relay. ReceiveAsync returns null when the relay closed the connection. The WebSocket
// implementation is WebSocketNostrRelayConnector.
#endregion

namespace TimeWarp.X402;

public interface INostrRelayConnector
{
  Task<INostrRelaySession> ConnectAsync(Uri relayUri, CancellationToken cancellationToken = default);
}
