#region Purpose
// Settings for the MPP evm charge method on one resource: RPC endpoint, chain, ERC-20 token, decimals, confirmations.
#endregion

#region Design
// draft-evm-charge-00. The recipient is the resource's PaymentOptions.PayTo (the same public
// receive address x402 pays), so there is one payee per resource. Currency is the ERC-20
// contract address (USDC by default, EvmNetworks). Decimals converts the dollar price to base
// units (USDC has 6). Confirmations is the depth a receipt needs (1 = included in a block, the
// draft's minimum). ClockSkew forgives block timestamps slightly behind the challenge's issue
// time. Only authorization is offered. Unlike hash and transaction it signs the challenge,
// and unlike Permit2 it needs no separate allowance. The x402 facilitator pays for submission
// (wevm/mppx src/x402/server/EvmCharge.ts). A private signed hash would need custom clients.
// Only Base Sepolia USDC has a configured, verified signing domain here.
#endregion

namespace TimeWarp.X402;

public sealed record EvmChargeOptions : MppMethodOptions
{
  public const string MethodName = "evm";

  public const string AuthorizationCredentialType = "authorization";

  public static bool SupportsChain(long chainId) => chainId == EvmNetworks.BaseSepoliaChainId;

  public override string Method => MethodName;

  public required Uri RpcUri { get; init; }

  public required long ChainId { get; init; }

  public required string Currency { get; init; }

  public int Decimals { get; init; } = 6;

  public int Confirmations { get; init; } = 1;

  public TimeSpan ClockSkew { get; init; } = TimeSpan.FromSeconds(30);
}
