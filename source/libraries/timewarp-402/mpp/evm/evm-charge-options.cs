#region Purpose
// Settings for the MPP evm charge method on one resource: RPC endpoint, chain, ERC-20 token, decimals, confirmations.
#endregion

#region Design
// draft-evm-charge-00. The recipient is the resource's PaymentOptions.PayTo (the same public
// receive address x402 pays), so there is one payee per resource. Currency is the ERC-20
// contract address (USDC by default, EvmNetworks). Decimals converts the dollar price to base
// units (USDC has 6). Confirmations is the depth a receipt needs (1 = included in a block, the
// draft's minimum). ClockSkew forgives block timestamps slightly behind the challenge's issue
// time. Only the hash credential is advertised: permit2, authorization, and transaction make
// the server submit a transaction and pay gas, which needs a hot wallet (no merchant keys).
#endregion

namespace TimeWarp.X402;

public sealed record EvmChargeOptions : MppMethodOptions
{
  public const string MethodName = "evm";

  public const string HashCredentialType = "hash";

  public static bool SupportsChain(long chainId) => chainId == EvmNetworks.BaseSepoliaChainId;

  public override string Method => MethodName;

  public required Uri RpcUri { get; init; }

  public required long ChainId { get; init; }

  public required string Currency { get; init; }

  public int Decimals { get; init; } = 6;

  public int Confirmations { get; init; } = 1;

  public TimeSpan ClockSkew { get; init; } = TimeSpan.FromSeconds(30);
}
