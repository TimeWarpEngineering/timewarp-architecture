#region Purpose
// Outcome of WebAuthnRegistration.Verify: either the verified credential id + public key, or why
// verification failed.
#endregion

#region Design
// Private constructor + internal factory methods (Success/Failure) instead of public settable
// properties — a caller can never construct a "valid" result with mismatched fields. CredentialId
// and CosePublicKey return defensive ToArray copies (mirrors Credential's own byte[] copy-on-get,
// D8) so a caller cannot mutate the verifier's internal buffers.
#endregion

namespace TimeWarp.Identity;

public sealed class WebAuthnRegistrationResult
{
  private readonly byte[] CredentialIdField;
  private readonly byte[] CosePublicKeyField;
  private readonly byte[]? AaguidField;

  private WebAuthnRegistrationResult(
    bool isValid,
    WebAuthnFailureReason webAuthnFailureReason,
    byte[] credentialId,
    byte[] cosePublicKey,
    byte[]? aaguid)
  {
    IsValid = isValid;
    WebAuthnFailureReason = webAuthnFailureReason;
    CredentialIdField = credentialId;
    CosePublicKeyField = cosePublicKey;
    AaguidField = aaguid;
  }

  public bool IsValid { get; }

  public WebAuthnFailureReason WebAuthnFailureReason { get; }

#pragma warning disable CA1819 // Binary material is intentionally exposed as byte[] copies
  public byte[] CredentialId => CredentialIdField.ToArray();

  public byte[] CosePublicKey => CosePublicKeyField.ToArray();

  public byte[] Aaguid => AaguidField is null ? [] : AaguidField.ToArray();
#pragma warning restore CA1819

  internal static WebAuthnRegistrationResult Success(byte[] credentialId, byte[] cosePublicKey, byte[]? aaguid) =>
    new(true, WebAuthnFailureReason.None, credentialId, cosePublicKey, aaguid?.ToArray());

  internal static WebAuthnRegistrationResult Failure(WebAuthnFailureReason webAuthnFailureReason) =>
    new(false, webAuthnFailureReason, [], [], aaguid: null);
}
