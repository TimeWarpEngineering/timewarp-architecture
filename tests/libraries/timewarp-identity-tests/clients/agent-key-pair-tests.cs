#region Purpose
// Tests for AgentKeyPair: key id and public key match the server's derivation, signatures verify
// through AgentKeyProof, and keys the server would refuse are rejected at import.
#endregion

#region Design
// AgentKeyProof.Verify and AgentPublicKey.TryParse are the server's checks, so a pass here means the
// server accepts what the pair sends.
#endregion

namespace AgentKeyPair_;

internal class Keys_And_Signatures
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Keys_And_Signatures>();

  public static Task KeyId_is_base64url_SHA256_of_the_SPKI_public_key()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    byte[] spki = agentKeyPair.ExportSubjectPublicKeyInfo();

    AgentPublicKey.TryParse(spki, out byte[] keyId).ShouldBeTrue();
    agentKeyPair.KeyId.ShouldBe(Base64Url.EncodeToString(keyId));
    agentKeyPair.KeyId.ShouldBe(Base64Url.EncodeToString(SHA256.HashData(spki)));
    agentKeyPair.PublicKey.ShouldBe(Base64Url.EncodeToString(spki));
    return Task.CompletedTask;
  }

  public static Task Registration_signature_verifies_and_fails_as_a_token_signature()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = agentKeyPair.Sign(AgentKeyCeremonyType.Registration, challenge);
    byte[] spki = agentKeyPair.ExportSubjectPublicKeyInfo();

    AgentKeyProof.Verify(AgentKeyCeremonyType.Registration, spki, challenge, signature).IsValid.ShouldBeTrue();
    AgentKeyProof.Verify(AgentKeyCeremonyType.TokenIssuance, spki, challenge, signature).AgentKeyFailureReason
      .ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Token_signature_verifies()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = agentKeyPair.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    AgentKeyProof.Verify(AgentKeyCeremonyType.TokenIssuance, agentKeyPair.ExportSubjectPublicKeyInfo(), challenge, signature)
      .IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Pkcs8_pem_round_trips_to_the_same_key()
  {
    using AgentKeyPair generatedAgentKeyPair = AgentKeyPair.Generate();
    using AgentKeyPair loadedAgentKeyPair = AgentKeyPair.FromPem(generatedAgentKeyPair.ExportPkcs8Pem());

    loadedAgentKeyPair.KeyId.ShouldBe(generatedAgentKeyPair.KeyId);
    loadedAgentKeyPair.PublicKey.ShouldBe(generatedAgentKeyPair.PublicKey);
    return Task.CompletedTask;
  }

  public static Task Sec1_ec_private_key_pem_is_accepted()
  {
    using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    string sec1Pem = ecdsa.ExportECPrivateKeyPem();

    using AgentKeyPair agentKeyPair = AgentKeyPair.FromPem(sec1Pem);

    agentKeyPair.PublicKey.ShouldBe(Base64Url.EncodeToString(ecdsa.ExportSubjectPublicKeyInfo()));
    return Task.CompletedTask;
  }

  public static Task P384_key_is_rejected()
  {
    using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);

    Should.Throw<ArgumentException>(() => AgentKeyPair.FromPem(ecdsa.ExportPkcs8PrivateKeyPem()));
    return Task.CompletedTask;
  }

  public static Task Public_key_only_pem_is_rejected()
  {
    using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    Should.Throw<ArgumentException>(() => AgentKeyPair.FromPem(ecdsa.ExportSubjectPublicKeyInfoPem()));
    return Task.CompletedTask;
  }

  public static Task Rsa_key_is_rejected()
  {
    using RSA rsa = RSA.Create(2048);

    Should.Throw<ArgumentException>(() => AgentKeyPair.FromPem(rsa.ExportPkcs8PrivateKeyPem()));
    return Task.CompletedTask;
  }
}
