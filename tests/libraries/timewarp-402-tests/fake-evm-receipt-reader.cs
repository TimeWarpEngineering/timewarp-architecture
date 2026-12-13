#region Purpose
// CI-safe IEvmReceiptReader double: returns seeded receipts by tx hash and never reaches a chain.
#endregion

#region Design
// Shared by the MPP rail, gate, and metered suites. Unknown hashes return null (not found or
// pending). ThrowOnRead simulates a node or transport failure.
#endregion

namespace TimeWarp.X402.TestSupport;

internal sealed class FakeEvmReceiptReader : IEvmReceiptReader
{
  private readonly Dictionary<string, EvmTransactionReceipt> Receipts = new(StringComparer.OrdinalIgnoreCase);

  public int ReadCalls { get; private set; }

  public bool ThrowOnRead { get; set; }

  public void Add(EvmTransactionReceipt evmTransactionReceipt) =>
    Receipts[evmTransactionReceipt.TransactionHash] = evmTransactionReceipt;

  public Task<EvmTransactionReceipt?> GetReceiptAsync(Uri rpcUri, string transactionHash, CancellationToken cancellationToken = default)
  {
    ReadCalls++;
    if (ThrowOnRead)
    {
      throw new EvmRpcException("simulated node failure");
    }

    return Task.FromResult(Receipts.GetValueOrDefault(transactionHash));
  }
}
