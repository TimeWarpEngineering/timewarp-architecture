#region Purpose
// RFC 9457 problem type URIs that draft-httpauth-payment-01 section 8 registers for Payment failures.
#endregion

#region Design
// Every type here answers 402 with a fresh challenge. The EVM charge draft limits its own failures
// to malformed-credential, invalid-challenge, and verification-failed; payment-expired and
// payment-required come from the base scheme. Hosts put the URI in the problem body's type member.
#endregion

namespace TimeWarp.X402;

public static class MppProblemTypes
{
  public const string BaseUri = "https://paymentauth.org/problems/";

  public const string PaymentRequired = BaseUri + "payment-required";

  public const string PaymentExpired = BaseUri + "payment-expired";

  public const string VerificationFailed = BaseUri + "verification-failed";

  public const string MalformedCredential = BaseUri + "malformed-credential";

  public const string InvalidChallenge = BaseUri + "invalid-challenge";

  public const string InvalidPayload = BaseUri + "invalid-payload";
}
