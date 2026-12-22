#region Purpose
// Agent key proof accepts a matching registration or token signature and rejects a tampered,
// replayed, or unsupported key.
#endregion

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
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = softwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, softwareAgentKey.SpkiPublicKey, challenge, signature);

    agentKeyProofResult.IsValid.ShouldBeTrue();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Happy_path_token_issuance_succeeds()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = softwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.TokenIssuance, softwareAgentKey.SpkiPublicKey, challenge, signature);

    agentKeyProofResult.IsValid.ShouldBeTrue();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Tampered_signature_fails()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = softwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);
    signature[0] ^= 0xFF;

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, softwareAgentKey.SpkiPublicKey, challenge, signature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Wrong_challenge_fails()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] signedChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] expectedChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = softwareAgentKey.Sign(AgentKeyCeremonyType.Registration, signedChallenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, softwareAgentKey.SpkiPublicKey, expectedChallenge, signature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Cross_ceremony_replay_fails()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] registrationSignature = softwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.TokenIssuance, softwareAgentKey.SpkiPublicKey, challenge, registrationSignature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Cross_ceremony_replay_fails_the_other_direction()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] tokenSignature = softwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, softwareAgentKey.SpkiPublicKey, challenge, tokenSignature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Wrong_key_fails()
  {
    var signerSoftwareAgentKey = new SoftwareAgentKey(useSecondKey: true);
    var claimedSoftwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = signerSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, claimedSoftwareAgentKey.SpkiPublicKey, challenge, signature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Empty_public_key_fails_without_throwing()
  {
    byte[] challenge = RandomNumberGenerator.GetBytes(32);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, [], challenge, [1, 2, 3]);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.MalformedPublicKey);
    return Task.CompletedTask;
  }

  public static Task Empty_signature_fails_without_throwing()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, softwareAgentKey.SpkiPublicKey, challenge, []);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Empty_challenge_fails_without_throwing()
  {
    var softwareAgentKey = new SoftwareAgentKey();

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, softwareAgentKey.SpkiPublicKey, [], [1, 2, 3]);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Rsa_public_key_is_rejected_as_malformed()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = softwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, SoftwareAgentKey.RsaSpki, challenge, signature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.MalformedPublicKey);
    return Task.CompletedTask;
  }

  public static Task P384_public_key_is_rejected_as_unsupported_algorithm()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = softwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, SoftwareAgentKey.P384Spki, challenge, signature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.UnsupportedAlgorithm);
    return Task.CompletedTask;
  }

  public static Task P1363_signature_format_is_rejected()
  {
    using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    byte[] spki = ecdsa.ExportSubjectPublicKeyInfo();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signedData = AgentKeyProof.BuildSignedData(AgentKeyCeremonyType.Registration, challenge);
    byte[] p1363Signature = ecdsa.SignData(signedData, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, spki, challenge, p1363Signature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }
}
