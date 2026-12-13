#region Purpose
// Consume-once store for payment references (an EVM tx hash) so one on-chain payment buys one call.
#endregion

#region Design
// Same posture as ICreditLedger receipts: TryConsumeAsync is the atomic check-and-record (true
// the first time a key is spent, false on every replay), and IsConsumedAsync is a cheap
// pre-check before a remote receipt lookup. The key is the method's replay key and starts with
// the method name and a colon (evm:<chain id>:<tx hash>, lightning:<payment hash>). This package
// ships the in-memory store (one process, tests); a host with more than one replica registers a
// durable one behind this interface (the template's EfPaymentReferenceStore, an insert on a unique
// key, when its postgres flag is on), so a reference spent on one replica is spent on all. The EVM
// method also rejects a transaction mined before the challenge was issued, so even the in-memory
// store does not reopen old payments after a restart.
#endregion

namespace TimeWarp.X402;

public interface IPaymentReferenceStore
{
  Task<bool> IsConsumedAsync(string reference, CancellationToken cancellationToken = default);

  Task<bool> TryConsumeAsync(string reference, CancellationToken cancellationToken = default);
}
