#region Purpose
// Failure of one NWC call: a wallet error code from the response, or a transport failure on every relay.
#endregion

#region Design
// Code is the NIP-47 error code when the wallet answered (FromWallet true: RESTRICTED,
// UNSUPPORTED_ENCRYPTION, NOT_FOUND, ...) or a local code when it did not (RELAY_UNAVAILABLE,
// TIMEOUT, INVALID_RESPONSE). Messages name relays and codes only, never the connection string
// or its secret, so a host may log them.
#endregion

namespace TimeWarp.X402;

public sealed class NwcException : Exception
{
  public const string RelayUnavailable = "RELAY_UNAVAILABLE";

  public const string Timeout = "TIMEOUT";

  public const string InvalidResponse = "INVALID_RESPONSE";

  public const string UnsupportedEncryption = "UNSUPPORTED_ENCRYPTION";

  public NwcException()
    : this(InvalidResponse, "NWC call failed.", fromWallet: false)
  {
  }

  public NwcException(string message)
    : this(InvalidResponse, message, fromWallet: false)
  {
  }

  public NwcException(string message, Exception innerException)
    : base(message, innerException)
  {
    Code = InvalidResponse;
  }

  public NwcException(string code, string message, bool fromWallet)
    : base(message)
  {
    Code = code;
    FromWallet = fromWallet;
  }

  public string Code { get; } = InvalidResponse;

  public bool FromWallet { get; }
}
