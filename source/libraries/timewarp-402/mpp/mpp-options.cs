#region Purpose
// Per-resource MPP settings: the realm, the challenge lifetime, the credential field, and the payment methods offered.
#endregion

#region Design
// Rides PaymentOptions.Mpp beside the x402 settings: one paid resource offers both rails. Null
// Mpp (the host has no RPC URL, for example) means MPP is off and the resource is x402 only;
// that is not a misconfiguration and never turns a 402 into a 503. Methods is method-neutral:
// each entry is a MppMethodOptions subtype that a registered IMppMethod with the same Method
// name understands (EvmChargeOptions today; a lightning method plugs in the same way).
// CredentialHeader is null for Authorization, or MppHeaders.PaymentAuthorization when the
// resource already needs Authorization for another scheme (the metered route's agent bearer).
#endregion

namespace TimeWarp.X402;

public sealed record MppOptions
{
  public required string Realm { get; init; }

  public required IReadOnlyList<MppMethodOptions> Methods { get; init; }

  public TimeSpan ChallengeLifetime { get; init; } = TimeSpan.FromMinutes(5);

  public string? CredentialHeader { get; init; }
}

public abstract record MppMethodOptions
{
  public abstract string Method { get; }
}
