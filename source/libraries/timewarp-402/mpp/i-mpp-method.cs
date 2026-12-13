#region Purpose
// Port for one MPP payment method (evm today, lightning later): build its charge request and verify its credential.
#endregion

#region Design
// The scheme (MppRail) owns the challenge, id binding, expiry, replay store, and receipt; a
// method owns only what is method-specific: the request JSON for the charge intent (amount in
// its own base units, currency, recipient, methodDetails), the replay key a credential spends,
// and the proof check. BuildChargeRequest returns null when the method options do not fit this
// resource (unparseable price, wrong options type), and the rail then leaves the method out.
// VerifyAsync must not throw on client input or a remote failure; it returns MppMethodRejected.
#endregion

namespace TimeWarp.X402;

public interface IMppMethod
{
  string Name { get; }

  MppChargeRequest? BuildChargeRequest(PaymentOptions paymentOptions, MppMethodOptions mppMethodOptions);

  string? GetReplayKey(MppCredential mppCredential, MppMethodOptions mppMethodOptions);

  Task<MppMethodVerification> VerifyAsync(MppVerificationRequest mppVerificationRequest, CancellationToken cancellationToken = default);
}
