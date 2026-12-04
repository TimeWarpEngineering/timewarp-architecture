#region Purpose
// Shared passkey-registration ceremony preamble: decode → consume → verify → handle-exists.
// Used by AddPasskey and CompletePasskeyRegistration after their auth-guard / RP selection steps.
#endregion

#region Design
// Extracted from CompletePasskeyRegistration.Handler and AddPasskey.Handler (task 131-002): both
// ladders matched byte-for-byte after caller auth-guard + RP select, through the sequential
// FindCredentialByHandleAsync check. Callers keep: auth placement, RP selection, Principal mint /
// attach, AddCredential try/catch, session issue, and residual orphan notes.
//
// SECURITY-CRITICAL ORDER (one path, not N copies):
//   1. Decode CredentialId / ClientDataJson / AttestationObject (base64url) — fail MalformedPayload
//      before any store write.
//   2. Read challenge from clientDataJSON and TryConsume(Registration) BEFORE WebAuthnRegistration
//      .Verify — even a payload that later fails verification has already burned its challenge, so
//      a retry with a corrected payload must start a brand-new ceremony (StartPasskeyRegistration)
//      rather than resubmitting a tampered version of an already-answered one. Challenge consume
//      is one-time and intentional; RP select must already have run in the caller so a disallowed
//      host never reaches this method (and never burns a challenge).
//   3. WebAuthnRegistration.Verify binds rpIdHash/origin against the caller's selected relying party.
//   4. FindCredentialByHandleAsync BEFORE any Principal.Create / Credential.Create so the common
//      sequential duplicate-handle case 409s without minting an orphan Principal (Complete path)
//      or attaching a colliding credential (Add path). Concurrent same-handle races that pass this
//      check still surface at AddCredentialAsync; callers catch InvalidOperationException and map
//      to the same CredentialAlreadyRegistered problem.
//
// Does NOT consume challenges for Authentication — Registration only. Does NOT Issue sessions or
// create principals; those are handler-specific post-verify actions.
//
// Task 253: the consume also returns the challenge's PendingPrincipalId (pre-allocated by
// StartPasskeyRegistration for a new account; null when the start named the signed-in account) on
// Materials. The ceremony does not interpret it — Complete mints the principal with it (and
// refuses null); AddPasskey refuses non-null (its principal is the authenticated caller, so the
// stored name must be the caller's). Each caller enforces the kind of start it accepts.
//
// Round-1 M5 (AddPasskey): reusing WebAuthnCeremonyType.Registration for "add to existing principal"
// is intentional and safe — the challenge is an intent-agnostic liveness proof; principal targeting
// is enforced by the caller's auth boundary + ICurrentPrincipalAccessor, never by challenge type.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

internal static class PasskeyRegistrationCeremony
{
  internal sealed class Materials
  {
    public Materials(byte[] credentialId, byte[] cosePublicKey, byte[]? aaguid, string? providerLabel, PrincipalId? pendingPrincipalId)
    {
      CredentialId = credentialId;
      CosePublicKey = cosePublicKey;
      Aaguid = aaguid;
      ProviderLabel = providerLabel;
      PendingPrincipalId = pendingPrincipalId;
    }

    public byte[] CredentialId { get; }
    public byte[] CosePublicKey { get; }
    public byte[]? Aaguid { get; }
    public string? ProviderLabel { get; }
    public PrincipalId? PendingPrincipalId { get; }
  }

  public static async Task<OneOf<Materials, SharedProblemDetails>> TryCompleteAsync
  (
    string? credentialId,
    string? clientDataJson,
    string? attestationObject,
    WebAuthnRelyingParty webAuthnRelyingParty,
    IWebAuthnChallengeStore webAuthnChallengeStore,
    IPrincipalStore principalStore,
    CancellationToken cancellationToken
  )
  {
    if (!WebAuthnPayloadDecoder.TryDecode(credentialId, out byte[] credentialIdBytes)
      || !WebAuthnPayloadDecoder.TryDecode(clientDataJson, out byte[] clientDataJsonBytes)
      || !WebAuthnPayloadDecoder.TryDecode(attestationObject, out byte[] attestationObjectBytes))
    {
      return IdentityProblems.MalformedPayload("CredentialId, ClientDataJson, and AttestationObject");
    }

    if (!WebAuthnChallengeReader.TryReadChallenge(clientDataJsonBytes, out byte[] challenge)
      || !webAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? pendingPrincipalId))
    {
      return IdentityProblems.ChallengeInvalid("registration");
    }

    WebAuthnRegistrationResult verifyWebAuthnRegistrationResult =
      WebAuthnRegistration.Verify(webAuthnRelyingParty, challenge, clientDataJsonBytes, attestationObjectBytes, credentialIdBytes);

    if (!verifyWebAuthnRegistrationResult.IsValid)
    {
      return IdentityProblems.PasskeyRegistrationVerificationFailed(verifyWebAuthnRegistrationResult.WebAuthnFailureReason);
    }

    Credential? existingCredential =
      await principalStore.FindCredentialByHandleAsync(CredentialType.Passkey, verifyWebAuthnRegistrationResult.CredentialId, cancellationToken);
    if (existingCredential is not null)
    {
      return IdentityProblems.CredentialAlreadyRegistered("passkey");
    }

    byte[] aaguid = verifyWebAuthnRegistrationResult.Aaguid;
    string? providerLabel = PasskeyProviderNames.TryResolve(aaguid);
    return new Materials(
      verifyWebAuthnRegistrationResult.CredentialId,
      verifyWebAuthnRegistrationResult.CosePublicKey,
      aaguid.Length == 0 ? null : aaguid,
      providerLabel,
      pendingPrincipalId);
  }
}
