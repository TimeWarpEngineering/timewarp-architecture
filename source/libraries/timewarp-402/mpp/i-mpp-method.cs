#region Purpose
// Port for one MPP payment method (evm, lightning): build its charge request, issue it per challenge, and verify its credential.
#endregion

#region Design
// The scheme (MppRail) owns the challenge, id binding, expiry, replay store, and receipt; a
// method owns only what is method-specific: the request JSON for the charge intent (amount in
// its own base units, currency, recipient, methodDetails), the replay key a credential spends,
// and the proof check. BuildChargeRequest returns null when the method options do not fit this
// resource (unparseable price, wrong options type), and the rail then leaves the method out; it
// is also the offer discovery lists. IssueRequestAsync turns that request into the one a single
// challenge carries: evm returns it unchanged, lightning adds a fresh invoice (task 575-009). Null
// means this challenge goes out without the method (a wallet failure), never a 503.
// IsIssuedRequest is the verify-side match of an echoed request against the offer request: evm
// needs equality, lightning equality apart from its per-challenge methodDetails.
// VerifyAsync must not throw on client input or a remote failure; it returns MppMethodRejected.
#endregion

namespace TimeWarp.X402;

public interface IMppMethod
{
  string Name { get; }

  MppChargeRequest? BuildChargeRequest(PaymentOptions paymentOptions, MppMethodOptions mppMethodOptions);

  Task<JsonObject?> IssueRequestAsync(
    MppChargeRequest mppChargeRequest,
    MppMethodOptions mppMethodOptions,
    DateTimeOffset issuedAt,
    DateTimeOffset expiresAt,
    CancellationToken cancellationToken = default);

  bool IsIssuedRequest(JsonObject issuedRequestJsonObject, MppChargeRequest mppChargeRequest);

  string? GetReplayKey(MppCredential mppCredential, MppMethodOptions mppMethodOptions);

  Task<MppMethodVerification> VerifyAsync(MppVerificationRequest mppVerificationRequest, CancellationToken cancellationToken = default);
}
