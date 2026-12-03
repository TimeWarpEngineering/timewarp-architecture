#region Purpose
// Canonical x402 v2 HTTP header names for buyer/seller interop (@x402/fetch).
#endregion

namespace TimeWarp.X402;

public static class PaymentHeaders
{
  public const string PaymentRequired = "PAYMENT-REQUIRED";

  public const string PaymentSignature = "PAYMENT-SIGNATURE";

  public const string PaymentResponse = "PAYMENT-RESPONSE";
}
