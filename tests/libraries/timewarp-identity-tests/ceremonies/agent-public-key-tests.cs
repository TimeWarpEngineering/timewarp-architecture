#region Purpose
// Parsing an agent public key accepts P-256 SPKI, derives the key id from those bytes, and rejects
// RSA, P-384, and malformed input.
#endregion

namespace AgentPublicKey_;

internal class TryParse
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryParse>();

  public static Task Happy_path_p256_succeeds()
  {
    var softwareAgentKey = new SoftwareAgentKey();

    AgentPublicKey.TryParse(softwareAgentKey.SpkiPublicKey, out byte[] keyId).ShouldBeTrue();
    keyId.ShouldBe(SHA256.HashData(softwareAgentKey.SpkiPublicKey));
    return Task.CompletedTask;
  }

  public static Task KeyId_is_sha256_of_the_exact_spki_bytes()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] spki = softwareAgentKey.SpkiPublicKey;

    AgentPublicKey.TryParse(spki, out byte[] keyId).ShouldBeTrue();
    keyId.ShouldBe(SHA256.HashData(spki));
    keyId.Length.ShouldBe(32);
    return Task.CompletedTask;
  }

  public static Task Empty_array_fails_without_throwing()
  {
    AgentPublicKey.TryParse([], out byte[] keyId).ShouldBeFalse();
    keyId.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Oversized_array_fails_without_throwing()
  {
    byte[] oversized = new byte[(2 * 1024) + 1];

    AgentPublicKey.TryParse(oversized, out byte[] keyId).ShouldBeFalse();
    keyId.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Truncated_der_fails_without_throwing()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] truncated = softwareAgentKey.SpkiPublicKey[..^10];

    AgentPublicKey.TryParse(truncated, out byte[] keyId).ShouldBeFalse();
    keyId.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Severely_truncated_der_fails_without_throwing()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] truncated = softwareAgentKey.SpkiPublicKey[..3];

    AgentPublicKey.TryParse(truncated, out byte[] keyId).ShouldBeFalse();
    keyId.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Trailing_bytes_fail_without_throwing()
  {
    var softwareAgentKey = new SoftwareAgentKey();
    byte[] trailing = [.. softwareAgentKey.SpkiPublicKey, 0xDE, 0xAD, 0xBE, 0xEF];

    AgentPublicKey.TryParse(trailing, out byte[] keyId).ShouldBeFalse();
    keyId.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Garbage_bytes_fail_without_throwing()
  {
    byte[] garbage = [0xFF, 0xFF, 0xFF, 0x00, 0x01];

    AgentPublicKey.TryParse(garbage, out byte[] keyId).ShouldBeFalse();
    keyId.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Rsa_spki_is_rejected()
  {
    AgentPublicKey.TryParse(SoftwareAgentKey.RsaSpki, out byte[] keyId).ShouldBeFalse();
    keyId.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task P384_spki_is_rejected()
  {
    AgentPublicKey.TryParse(SoftwareAgentKey.P384Spki, out byte[] keyId).ShouldBeFalse();
    keyId.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Distinct_keys_produce_distinct_key_ids()
  {
    var key1SoftwareAgentKey = new SoftwareAgentKey();
    var key2SoftwareAgentKey = new SoftwareAgentKey(useSecondKey: true);

    AgentPublicKey.TryParse(key1SoftwareAgentKey.SpkiPublicKey, out byte[] keyId1).ShouldBeTrue();
    AgentPublicKey.TryParse(key2SoftwareAgentKey.SpkiPublicKey, out byte[] keyId2).ShouldBeTrue();

    keyId1.ShouldNotBe(keyId2);
    return Task.CompletedTask;
  }
}
