#region Purpose
// Validates EVM receive addresses so misconfigured payTo never emits a 402 challenge.
#endregion

namespace TimeWarp.X402;

using System.Text.RegularExpressions;
public static partial class PayToValidator
{
  private const string ZeroAddress = "0x0000000000000000000000000000000000000000";

  public static bool IsValid(string? payTo)
  {
    if (string.IsNullOrWhiteSpace(payTo))
    {
      return false;
    }

    if (!EvmAddressRegex().IsMatch(payTo))
    {
      return false;
    }

    return !string.Equals(payTo, ZeroAddress, StringComparison.OrdinalIgnoreCase);
  }

  [GeneratedRegex("^0x[a-fA-F0-9]{40}$", RegexOptions.CultureInvariant)]
  private static partial Regex EvmAddressRegex();
}
