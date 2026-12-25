#region Purpose
// Operator settings for the MPP rail on one paid surface (tip, metered, checkout): the evm RPC endpoint and token, the Lightning block, and the challenge lifetime.
#endregion

#region Design
// Each payment options section (TipOptions, MeteredCapabilityOptions, CheckoutOptions) has one
// MppSettings block, so a surface can offer MPP or not on its own network (task 575-007). An
// unset RpcUri is the off switch: ToMppOptions returns null and the surface stays x402 only. That
// is not a misconfiguration and never turns a 402 into a 503. The recipient is the section's
// PayTo and the chain is its Network (CAIP-2 eip155:<id>). TokenAddress overrides the token; when
// empty the section's x402 Asset is used if it is an address, else Circle USDC on
// Base Sepolia (EvmNetworks). The RPC endpoint is read-only (receipt lookups); no key lives here.
// CredentialHeader is the field the challenge tells the client to use: null for Authorization, or
// Payment-Authorization on a route that already needs Authorization for an agent bearer.
// Lightning (task 575-009) is a second, independent switch: a Lightning block with an NWC
// connection adds the lightning method beside evm, or alone when RpcUri is unset. MPP is on when
// either method is on (Enabled); with neither, ToMppOptions returns null as before. Checkout
// passes includeLightning false: its total is per session, and Lightning has a fixed sats price.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class MppSettings
{
  public Uri? RpcUri { get; set; }

  public string? TokenAddress { get; set; }

  public int TokenDecimals { get; set; } = 6;

  public int Confirmations { get; set; } = 1;

  public int ChallengeLifetimeSeconds { get; set; } = 300;

  public LightningSettings LightningSettings { get; set; } = new();

  public bool EvmEnabled => RpcUri is not null && !string.IsNullOrWhiteSpace(RpcUri.OriginalString);

  public bool Enabled => EvmEnabled || LightningSettings.Enabled;

  public MppOptions? ToMppOptions(string network, string? asset, string realm, string? credentialHeader = null, bool includeLightning = true)
  {
    List<MppMethodOptions> methods = [];
    EvmChargeOptions? evmChargeOptions = ToEvmChargeOptions(network, asset);
    if (evmChargeOptions is not null)
    {
      methods.Add(evmChargeOptions);
    }

    LightningChargeOptions? lightningChargeOptions = includeLightning ? LightningSettings.ToLightningChargeOptions() : null;
    if (lightningChargeOptions is not null)
    {
      methods.Add(lightningChargeOptions);
    }

    if (methods.Count == 0)
    {
      return null;
    }

    return new MppOptions
    {
      Realm = realm,
      ChallengeLifetime = TimeSpan.FromSeconds(ChallengeLifetimeSeconds),
      CredentialHeader = credentialHeader,
      Methods = methods,
    };
  }

  public EvmChargeOptions? ToEvmChargeOptions(string network, string? asset)
  {
    if (!EvmEnabled || !EvmNetworks.TryParseChainId(network, out long chainId)
      || !EvmChargeOptions.SupportsChain(chainId))
    {
      return null;
    }

    string? currency = !string.IsNullOrWhiteSpace(TokenAddress) ? TokenAddress.Trim()
      : EvmNetworks.IsAddress(asset) ? asset
      : EvmNetworks.DefaultUsdc(chainId);
    if (!string.Equals(currency, EvmNetworks.BaseSepoliaUsdc, StringComparison.OrdinalIgnoreCase) || TokenDecimals != 6)
    {
      return null;
    }

    return new EvmChargeOptions
    {
      RpcUri = RpcUri!,
      ChainId = chainId,
      Currency = EvmNetworks.BaseSepoliaUsdc,
      Decimals = TokenDecimals,
      Confirmations = Confirmations,
    };
  }
}
