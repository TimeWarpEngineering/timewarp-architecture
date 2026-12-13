#region Purpose
// Consume-once store for payment references (an EVM tx hash) so one on-chain payment buys one call.
#endregion

#region Design
// Same posture as ICreditLedger receipts: TryConsumeAsync is the atomic check-and-record (true
// the first time a key is spent, false on every replay), and IsConsumedAsync is a cheap
// pre-check before a remote receipt lookup. A durable store (EF, Redis) replaces the in-memory
// one behind this interface; until then a restart forgets spent keys, which is why the EVM
// method also rejects a transaction mined before the challenge was issued.
#endregion

namespace TimeWarp.X402;

public interface IPaymentReferenceStore
{
  Task<bool> IsConsumedAsync(string reference, CancellationToken cancellationToken = default);

  Task<bool> TryConsumeAsync(string reference, CancellationToken cancellationToken = default);
}
