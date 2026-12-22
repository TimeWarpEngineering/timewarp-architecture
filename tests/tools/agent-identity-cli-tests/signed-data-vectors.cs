#region Purpose
// Agent key signed-data prefixes stay domain-separated, and a key file round-trips without a silent
// overwrite.
#endregion

namespace AgentKeyFile_;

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

  public static Task Keygen_pem_signs_a_registration_that_AgentKeyProof_verifies()
  {
    using AgentKeyPair generatedAgentKeyPair = AgentKeyPair.Generate();
    using AgentKeyPair loadedAgentKeyPair = AgentKeyPair.FromPem(generatedAgentKeyPair.ExportPkcs8Pem());

    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] signature = loadedAgentKeyPair.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(
      AgentKeyCeremonyType.Registration,
      generatedAgentKeyPair.ExportSubjectPublicKeyInfo(),
      challenge,
      signature);

    agentKeyProofResult.IsValid.ShouldBeTrue();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Registration_signature_fails_Token_verify()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();

    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] registrationSignature = agentKeyPair.Sign(AgentKeyCeremonyType.Registration, challenge);

    AgentKeyProofResult agentKeyProofResult = AgentKeyProof.Verify(
      AgentKeyCeremonyType.TokenIssuance,
      agentKeyPair.ExportSubjectPublicKeyInfo(),
      challenge,
      registrationSignature);

    agentKeyProofResult.IsValid.ShouldBeFalse();
    agentKeyProofResult.AgentKeyFailureReason.ShouldBe(AgentKeyFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Keygen_SPKI_parses_and_KeyId_matches_SHA256()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    byte[] spki = agentKeyPair.ExportSubjectPublicKeyInfo();

    AgentPublicKey.TryParse(spki, out byte[] keyId).ShouldBeTrue();
    agentKeyPair.KeyId.ShouldBe(Base64Url.EncodeToString(keyId));
    keyId.SequenceEqual(SHA256.HashData(spki)).ShouldBeTrue();

    agentKeyPair.KeyId.ShouldNotContain("+");
    agentKeyPair.KeyId.ShouldNotContain("/");
    return Task.CompletedTask;
  }

  public static Task Key_file_round_trips_PEM_and_KeyId()
  {
    using AgentKeyPair generatedAgentKeyPair = AgentKeyPair.Generate();
    string path = Path.Combine(Path.GetTempPath(), $"agent-key-{Guid.NewGuid():N}.pem");

    try
    {
      AgentKeyFile.Write(path, generatedAgentKeyPair.ExportPkcs8Pem(), force: true);
      using AgentKeyPair loadedAgentKeyPair = AgentKeyFile.Load(path, () => null);

      loadedAgentKeyPair.PublicKey.ShouldBe(generatedAgentKeyPair.PublicKey);
      loadedAgentKeyPair.KeyId.ShouldBe(generatedAgentKeyPair.KeyId);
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

  public static Task Key_file_write_refuses_overwrite_without_force()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    string path = Path.Combine(Path.GetTempPath(), $"agent-key-{Guid.NewGuid():N}.pem");

    try
    {
      AgentKeyFile.Write(path, agentKeyPair.ExportPkcs8Pem(), force: false);
      Should.Throw<InvalidOperationException>(() => AgentKeyFile.Write(path, agentKeyPair.ExportPkcs8Pem(), force: false));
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

  public static Task Key_file_write_refuses_standard_input_path()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();

    Should.Throw<InvalidOperationException>(() => AgentKeyFile.Write(AgentKeyFile.StandardInputPath, agentKeyPair.ExportPkcs8Pem(), force: true));
    return Task.CompletedTask;
  }
}
