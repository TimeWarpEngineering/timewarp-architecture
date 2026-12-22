#region Purpose
// WebAuthn authentication accepts a matching ES256 or RS256 assertion and rejects a tampered
// signature, the wrong challenge, or a missing user presence.
#endregion

#region Design
// Public_host_assertion_fails_when_selected_rp_is_localhost: InteractiveServer loopback Host is localhost while the authenticator assertion is bound to the public share host. Empty Origins → origin host must equal selected RP ID.
// SignCount_regressing_still_passes: Credential keeps no sign count, so a count a cloned authenticator would report still verifies.
#endregion

namespace WebAuthnAuthentication_;

internal class Verify
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Verify>();

  private static readonly WebAuthnRelyingParty WebAuthnRelyingParty = new("localhost", "Test RP", []);
  private const string Origin = "https://localhost:7000";

  public static Task Happy_path_es256_succeeds()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeTrue();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Happy_path_rs256_succeeds()
  {
    var softwareAuthenticator = new SoftwareAuthenticator(useRsa: true);
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeTrue();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Tampered_signature_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);
    signature[0] ^= 0xFF;

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeFalse();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Tampered_authenticatorData_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] signedAuthenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, signCount: 1);
    byte[] signature = softwareAuthenticator.Sign(signedAuthenticatorData, clientDataJson);

    byte[] tamperedAuthenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, signCount: 2);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, tamperedAuthenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeFalse();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.SignatureInvalid);
    return Task.CompletedTask;
  }

  public static Task Wrong_challenge_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] signedChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] expectedChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", signedChallenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, expectedChallenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeFalse();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.ChallengeMismatch);
    return Task.CompletedTask;
  }

  public static Task Wrong_origin_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, "https://evil.example");
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeFalse();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.OriginMismatch);
    return Task.CompletedTask;
  }

  public static Task RpIdHash_mismatch_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData("evil.example");
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeFalse();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.RpIdHashMismatch);
    return Task.CompletedTask;
  }

  public static Task Public_host_assertion_fails_when_selected_rp_is_localhost()
  {
    const string publicRpId = "arch.timewarp.work";
    const string publicOrigin = "https://arch.timewarp.work";
    WebAuthnRelyingParty loopbackRpWebAuthnRelyingParty = new("localhost", "Test RP", []);

    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, publicOrigin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(publicRpId);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult =
      WebAuthnAuthentication.Verify(loopbackRpWebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeFalse();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.OriginMismatch);
    return Task.CompletedTask;
  }

  public static Task Public_host_assertion_succeeds_when_selected_rp_matches()
  {
    const string publicRpId = "arch.timewarp.work";
    const string publicOrigin = "https://arch.timewarp.work";
    WebAuthnRelyingParty publicRpWebAuthnRelyingParty = new(publicRpId, "Test RP", []);

    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, publicOrigin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(publicRpId);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult =
      WebAuthnAuthentication.Verify(publicRpWebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeTrue();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task UserPresence_clear_is_rejected()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, userPresent: false);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeFalse();
    webAuthnAssertionResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.UserPresenceRequired);
    return Task.CompletedTask;
  }

  public static Task UserVerification_clear_is_accepted()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, userVerified: false);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task SignCount_zero_passes()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, signCount: 0);
    byte[] signature = softwareAuthenticator.Sign(authenticatorData, clientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult = WebAuthnAuthentication.Verify(WebAuthnRelyingParty, challenge, softwareAuthenticator.CosePublicKey, clientDataJson, authenticatorData, signature);

    webAuthnAssertionResult.IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task SignCount_regressing_still_passes()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();

    byte[] firstChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] firstClientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", firstChallenge, Origin);
    byte[] firstAuthenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, signCount: 100);
    byte[] firstSignature = softwareAuthenticator.Sign(firstAuthenticatorData, firstClientDataJson);
    WebAuthnAuthentication.Verify(WebAuthnRelyingParty, firstChallenge, softwareAuthenticator.CosePublicKey, firstClientDataJson, firstAuthenticatorData, firstSignature)
      .IsValid.ShouldBeTrue();

    byte[] secondChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] secondClientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", secondChallenge, Origin);
    byte[] secondAuthenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, signCount: 5);
    byte[] secondSignature = softwareAuthenticator.Sign(secondAuthenticatorData, secondClientDataJson);

    WebAuthnAssertionResult webAuthnAssertionResult =
      WebAuthnAuthentication.Verify(WebAuthnRelyingParty, secondChallenge, softwareAuthenticator.CosePublicKey, secondClientDataJson, secondAuthenticatorData, secondSignature);

    webAuthnAssertionResult.IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class BuildOptionsJson
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<BuildOptionsJson>();

  private static readonly WebAuthnRelyingParty WebAuthnRelyingParty = new("localhost", "Test RP", []);

  public static Task Includes_hybrid_client_device_hints_and_empty_allowCredentials()
  {
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    string json = WebAuthnAuthentication.BuildOptionsJson(WebAuthnRelyingParty, challenge);

    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement root = jsonDocument.RootElement;

    root.GetProperty("allowCredentials").GetArrayLength().ShouldBe(0);
    root.TryGetProperty("authenticatorAttachment", out _).ShouldBeFalse();

    string[] hints = root.GetProperty("hints").EnumerateArray().Select(e => e.GetString()!).ToArray();
    hints.ShouldContain("client-device");
    hints.ShouldContain("hybrid");
    return Task.CompletedTask;
  }
}
