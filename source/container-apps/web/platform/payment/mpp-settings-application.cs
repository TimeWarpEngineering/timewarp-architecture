#region Purpose
// Operator settings for the MPP rail on one paid surface (tip, metered, checkout): RPC endpoint, token, decimals, confirmations, challenge lifetime.
#endregion

#region Design
// Each payment options section (TipOptions, MeteredCapabilityOptions, CheckoutOptions) has one
// MppSettings block, so a surface can offer MPP or not on its own network (task 575-007). An
// unset RpcUri is the off switch: ToMppOptions returns null and the surface stays x402 only. That
// is not a misconfiguration and never turns a 402 into a 503. The recipient is the section's
// PayTo and the chain is its Network (CAIP-2 eip155:<id>). TokenAddress overrides the token; when
// empty the section's x402 Asset is used if it is an address, else Circle USDC on Base mainnet or
// Base Sepolia (EvmNetworks). The RPC endpoint is read-only (receipt lookups); no key lives here.
// CredentialHeader is the field the challenge tells the client to use: null for Authorization, or
// Payment-Authorization on a route that already needs Authorization for an agent bearer.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class MppSettings
{
  public Uri? RpcUri { get; set; }

  public string? TokenAddress { get; set; }

  public int TokenDecimals { get; set; } = 6;

  public int Confirmations { get; set; } = 1;

  public int ChallengeLifetimeSeconds { get; set; } = 300;

  public bool Enabled => RpcUri is not null && !string.IsNullOrWhiteSpace(RpcUri.OriginalString);

  public MppOptions? ToMppOptions(string network, string? asset, string realm, string? credentialHeader = null)
  {
    if (!Enabled || !EvmNetworks.TryParseChainId(network, out long chainId))
    {
      return null;
    }

    string? currency = !string.IsNullOrWhiteSpace(TokenAddress) ? TokenAddress.Trim()
      : EvmNetworks.IsAddress(asset) ? asset
      : EvmNetworks.DefaultUsdc(chainId);
    if (currency is null)
    {
      return null;
    }

    return new MppOptions
    {
      Realm = realm,
      ChallengeLifetime = TimeSpan.FromSeconds(ChallengeLifetimeSeconds),
      CredentialHeader = credentialHeader,
      Methods =
      [
        new EvmChargeOptions
        {
          RpcUri = RpcUri!,
          ChainId = chainId,
          Currency = currency,
          Decimals = TokenDecimals,
          Confirmations = Confirmations,
        },
      ],
    };
  }
}
