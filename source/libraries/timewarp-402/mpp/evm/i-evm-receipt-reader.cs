#region Purpose
// Port that reads a transaction receipt (plus chain id, block time, and chain head) from an EVM node.
#endregion

#region Design
// Null means the node knows no receipt for the hash (unknown or still pending). A transport or
// node error throws EvmRpcException (or HttpRequestException); EvmChargeMethod turns either into
// a verification-failed rejection so the client can retry with the same transaction.
#endregion

namespace TimeWarp.X402;

public interface IEvmReceiptReader
{
  Task<EvmTransactionReceipt?> GetReceiptAsync(Uri rpcUri, string transactionHash, CancellationToken cancellationToken = default);
}
