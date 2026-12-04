namespace AgentSigning_;

internal class BuildSignedData_And_Sign
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<BuildSignedData_And_Sign>();

  public static Task Registration_prefix_is_domain_separated()
  {
    byte[] challenge = [1, 2, 3, 4];
    byte[] signed = AgentKeyProof.BuildSignedData(AgentKeyCeremonyType.Registration, challenge);

    byte[] expectedPrefix = Encoding.UTF8.GetBytes("TimeWarp.Identity.AgentKey.Register.v1:");
    signed.AsSpan(0, expectedPrefix.Length).SequenceEqual(expectedPrefix).ShouldBeTrue();
    signed.AsSpan(expectedPrefix.Length).SequenceEqual(challenge).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Token_prefix_is_domain_separated()
  {
    byte[] challenge = [9, 8, 7, 6];
    byte[] signed = AgentKeyProof.BuildSignedData(AgentKeyCeremonyType.TokenIssuance, challenge);

    byte[] expectedPrefix = Encoding.UTF8.GetBytes("TimeWarp.Identity.AgentKey.Token.v1:");
    signed.AsSpan(0, expectedPrefix.Length).SequenceEqual(expectedPrefix).ShouldBeTrue();
    signed.AsSpan(expectedPrefix.Length).SequenceEqual(challenge).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Registration_and_Token_signed_data_differ_for_same_challenge()
  {
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] registration = AgentKeyProof.BuildSignedData(AgentKeyCeremonyType.Registration, challenge);
    byte[] token = AgentKeyProof.BuildSignedData(AgentKeyCeremonyType.TokenIssuance, challenge);

    registration.SequenceEqual(token).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Cli_Sign_registration_verifies_with_AgentKeyProof()
  {
    GeneratedKey generatedKey = AgentSigning.GenerateKey();
    using ECDsa ecdsa = ECDsa.Create();
    ecdsa.ImportFromPem(generatedKey.Pem);

    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = AgentSigning.Sign(ecdsa, AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(
      AgentKeyCeremonyType.Registration,
      generatedKey.SpkiPublicKey,
      challenge,
      signature);

    agentKeyProofResult.IsValid.ShouldBeTrue();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Registration_signature_fails_Token_verify()
  {
    GeneratedKey generatedKey = AgentSigning.GenerateKey();
    using ECDsa ecdsa = ECDsa.Create();
    ecdsa.ImportFromPem(generatedKey.Pem);

    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] registrationSignature = AgentSigning.Sign(ecdsa, AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(
      AgentKeyCeremonyType.TokenIssuance,
      generatedKey.SpkiPublicKey,
      challenge,
      registrationSignature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Keygen_SPKI_parses_and_KeyId_matches_SHA256()
  {
    GeneratedKey generatedKey = AgentSigning.GenerateKey();

    AgentPublicKey.TryParse(generatedKey.SpkiPublicKey, out byte[] keyId).ShouldBeTrue();
    keyId.SequenceEqual(generatedKey.KeyId).ShouldBeTrue();
    keyId.SequenceEqual(SHA256.HashData(generatedKey.SpkiPublicKey)).ShouldBeTrue();

    string b64url = AgentSigning.ToBase64Url(generatedKey.KeyId);
    b64url.ShouldNotContain("+");
    b64url.ShouldNotContain("/");
    AgentSigning.FromBase64Url(b64url).SequenceEqual(generatedKey.KeyId).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task LoadKey_round_trips_PEM_and_KeyId()
  {
    GeneratedKey generatedKey = AgentSigning.GenerateKey();
    string path = Path.Combine(Path.GetTempPath(), $"agent-key-{Guid.NewGuid():N}.pem");

    try
    {
      AgentSigning.WriteKeyFile(path, generatedKey.Pem, force: true);
      using LoadedKey loadedKey = AgentSigning.LoadKey(path);

      loadedKey.SpkiPublicKey.SequenceEqual(generatedKey.SpkiPublicKey).ShouldBeTrue();
      loadedKey.KeyId.SequenceEqual(generatedKey.KeyId).ShouldBeTrue();
    }
    finally
    {
      if (File.Exists(path))
      {
        File.Delete(path);
      }
    }

    return Task.CompletedTask;
  }
}
