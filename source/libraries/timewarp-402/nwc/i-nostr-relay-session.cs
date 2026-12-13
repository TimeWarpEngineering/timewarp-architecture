#region Purpose
// One open Nostr relay connection: send a NIP-01 text message, read the next one, or null when the relay closed.
#endregion

namespace TimeWarp.X402;

public interface INostrRelaySession : IAsyncDisposable
{
  Task SendAsync(string message, CancellationToken cancellationToken = default);

  Task<string?> ReceiveAsync(CancellationToken cancellationToken = default);
}
