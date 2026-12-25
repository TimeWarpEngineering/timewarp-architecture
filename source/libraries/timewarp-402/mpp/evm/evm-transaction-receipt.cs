#region Purpose
// The on-chain facts the EVM settlement check reads: chain, status, block, block time, chain head, sender, and logs.
#endregion

#region Design
// Produced by an IEvmReceiptReader (JSON-RPC in production, a fake in tests). LatestBlockNumber
// is the chain head at read time, so confirmations = LatestBlockNumber - BlockNumber + 1.
// EvmLog keeps topics and data as the 0x hex strings the node returns.
#endregion

namespace TimeWarp.X402;

public sealed record EvmTransactionReceipt
{
  public required string TransactionHash { get; init; }

  public required long ChainId { get; init; }

  public required bool Succeeded { get; init; }

  public required long BlockNumber { get; init; }

  public required DateTimeOffset BlockTimestamp { get; init; }

  public required long LatestBlockNumber { get; init; }

  public string? From { get; init; }

  public IReadOnlyList<EvmLog> Logs { get; init; } = [];
}

public sealed record EvmLog(string Address, IReadOnlyList<string> Topics, string Data);
