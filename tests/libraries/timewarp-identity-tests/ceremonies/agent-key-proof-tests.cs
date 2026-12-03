#region Design
// Cross_ceremony_replay_fails: a signature produced for Registration must not verify for
// TokenIssuance, even presented with the same challenge value, because the prefix differs.
// P1363_signature_format_is_rejected: only DER is accepted. P1363 is the same signature in
// another encoding, so it must fail against the correct key and challenge. A fresh key keeps
// that format rejection separate from a wrong-key failure.
#endregion

namespace AgentKeyProof_;

internal class Verify
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Verify>();

  public static Task Happy_path_registration_succeeds()
  {
    var key = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = key.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, key.SpkiPublicKey, challenge, signature);

    result.IsValid.ShouldBeTrue();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Happy_path_token_issuance_succeeds()
  {
    var key = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = key.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.TokenIssuance, key.SpkiPublicKey, challenge, signature);

    result.IsValid.ShouldBeTrue();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Tampered_signature_fails()
  {
    var key = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = key.Sign(AgentKeyCeremonyType.Registration, challenge);
    signature[0] ^= 0xFF;

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, key.SpkiPublicKey, challenge, signature);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Wrong_challenge_fails()
  {
    var key = new SoftwareAgentKey();
    byte[] signedChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] expectedChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = key.Sign(AgentKeyCeremonyType.Registration, signedChallenge);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, key.SpkiPublicKey, expectedChallenge, signature);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Cross_ceremony_replay_fails()
  {
    var key = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] registrationSignature = key.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.TokenIssuance, key.SpkiPublicKey, challenge, registrationSignature);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Cross_ceremony_replay_fails_the_other_direction()
  {
    var key = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] tokenSignature = key.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, key.SpkiPublicKey, challenge, tokenSignature);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Wrong_key_fails()
  {
    var signer = new SoftwareAgentKey(useSecondKey: true);
    var claimedKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = signer.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, claimedKey.SpkiPublicKey, challenge, signature);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Empty_public_key_fails_without_throwing()
  {
    byte[] challenge = RandomNumberGenerator.GetBytes(32);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, [], challenge, [1, 2, 3]);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.MalformedPublicKey);
    return Task.CompletedTask;
  }

  public static Task Empty_signature_fails_without_throwing()
  {
    var key = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, key.SpkiPublicKey, challenge, []);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Empty_challenge_fails_without_throwing()
  {
    var key = new SoftwareAgentKey();

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, key.SpkiPublicKey, [], [1, 2, 3]);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Rsa_public_key_is_rejected_as_malformed()
  {
    var key = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = key.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, SoftwareAgentKey.RsaSpki, challenge, signature);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.MalformedPublicKey);
    return Task.CompletedTask;
  }

  public static Task P384_public_key_is_rejected_as_unsupported_algorithm()
  {
    var key = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = key.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, SoftwareAgentKey.P384Spki, challenge, signature);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.UnsupportedAlgorithm);
    return Task.CompletedTask;
  }

  public static Task P1363_signature_format_is_rejected()
  {
    using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    byte[] spki = ecdsa.ExportSubjectPublicKeyInfo();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signedData = AgentKeyProof.BuildSignedData(AgentKeyCeremonyType.Registration, challenge);
    byte[] p1363Signature = ecdsa.SignData(signedData, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

    AgentKeyProofResult result = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, spki, challenge, p1363Signature);

    result.IsValid.ShouldBeFalse();
    result.FailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }
}
