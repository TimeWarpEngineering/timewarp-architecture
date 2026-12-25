#region Purpose
// EVM network facts the MPP evm method needs: the chain id inside a CAIP-2 network id, and the USDC contract on Base.
#endregion

#region Design
// x402 options name the network as CAIP-2 ("eip155:84532"); the MPP request names the chain as a
// number. MPP accepts only Circle's native USDC on Base Sepolia. IsAddress is the 20-byte hex shape
// (PayToValidator also refuses the zero address, which is a valid shape for a token check).
#endregion

namespace TimeWarp.X402;

public static partial class EvmNetworks
{
  public const long BaseMainnetChainId = 8453;

  public const long BaseSepoliaChainId = 84532;

  public const string BaseMainnetUsdc = "0x833589fCD6eDb6E08f4c7C32D4f71b54bdA02913";

  public const string BaseSepoliaUsdc = "0x036CbD53842c5426634e7929541eC2318f3dCF7e";

  public static bool TryParseChainId(string? network, out long chainId)
  {
    chainId = 0;
    if (string.IsNullOrWhiteSpace(network))
    {
      return false;
    }

    const string prefix = "eip155:";
    string trimmed = network.Trim();
    if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }

    return long.TryParse(trimmed[prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out chainId) && chainId > 0;
  }

  public static bool IsAddress(string? value) => value is not null && AddressRegex().IsMatch(value);

  public static bool IsTransactionHash(string? value) => value is not null && TransactionHashRegex().IsMatch(value);

  [GeneratedRegex("^0x[0-9a-fA-F]{40}$", RegexOptions.CultureInvariant)]
  private static partial Regex AddressRegex();

  [GeneratedRegex("^0x[0-9a-fA-F]{64}$", RegexOptions.CultureInvariant)]
  private static partial Regex TransactionHashRegex();
}
