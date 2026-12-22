#region Purpose
// WebAuthn registration accepts a matching ES256 attestation and rejects the wrong ceremony,
// challenge, origin, or an unsupported algorithm.
#endregion

#region Design
// Wrong_ceremony_type_fails: "webauthn.get" instead of "webauthn.create" — an authentication clientData replayed against the registration endpoint.
// Weak_rsa_modulus_fails: Whose modulus is only 512 bits must be rejected — CoseKey.TryCreateVerifier's MinimumRsaModulusBits check, not RSA.ImportParameters (which would happily import it).
// Fmt_packed_with_garbage_attStmt_is_accepted: Locks the template posture: attStmt is ignored regardless of what fmt an authenticator returns — a "packed" attestation with nonsense attStmt content must still verify, because this verifier never parses attStmt for any fmt.
#endregion

namespace WebAuthnRegistration_;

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
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, includeAttestedCredentialData: true);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeTrue();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.None);
    webAuthnRegistrationResult.CredentialId.ShouldBe(softwareAuthenticator.CredentialId);
    webAuthnRegistrationResult.CosePublicKey.ShouldBe(softwareAuthenticator.CosePublicKey);
    return Task.CompletedTask;
  }

  public static Task Wrong_ceremony_type_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, includeAttestedCredentialData: true);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.WrongCeremonyType);
    return Task.CompletedTask;
  }

  public static Task Wrong_challenge_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] signedChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] expectedChallenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", signedChallenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, includeAttestedCredentialData: true);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, expectedChallenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.ChallengeMismatch);
    return Task.CompletedTask;
  }

  public static Task Wrong_origin_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, "https://evil.example");
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, includeAttestedCredentialData: true);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.OriginMismatch);
    return Task.CompletedTask;
  }

  public static Task RpIdHash_mismatch_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData("evil.example", includeAttestedCredentialData: true);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.RpIdHashMismatch);
    return Task.CompletedTask;
  }

  public static Task UserPresence_clear_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, userPresent: false, includeAttestedCredentialData: true);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.UserPresenceRequired);
    return Task.CompletedTask;
  }

  public static Task AttestedCredentialData_clear_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, includeAttestedCredentialData: false);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.MissingAttestedCredentialData);
    return Task.CompletedTask;
  }

  public static Task CredentialId_mismatch_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, includeAttestedCredentialData: true);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    byte[] differentCredentialId = [9, 9, 9, 9];

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, differentCredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.CredentialIdMismatch);
    return Task.CompletedTask;
  }

  public static Task Unsupported_algorithm_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData
    (
      WebAuthnRelyingParty.Id,
      includeAttestedCredentialData: true,
      cosePublicKeyOverride: SoftwareAuthenticator.BuildUnsupportedAlgorithmCoseKey()
    );
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.UnsupportedAlgorithm);
    return Task.CompletedTask;
  }

  public static Task Weak_rsa_modulus_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData
    (
      WebAuthnRelyingParty.Id,
      includeAttestedCredentialData: true,
      cosePublicKeyOverride: SoftwareAuthenticator.BuildWeakRsaCoseKey()
    );
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.UnsupportedAlgorithm);
    return Task.CompletedTask;
  }

  public static Task Empty_rsa_modulus_fails_without_throwing()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData
    (
      WebAuthnRelyingParty.Id,
      includeAttestedCredentialData: true,
      cosePublicKeyOverride: SoftwareAuthenticator.BuildEmptyModulusRsaCoseKey()
    );
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.UnsupportedAlgorithm);
    return Task.CompletedTask;
  }

  public static Task Empty_rsa_exponent_fails_without_throwing()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData
    (
      WebAuthnRelyingParty.Id,
      includeAttestedCredentialData: true,
      cosePublicKeyOverride: SoftwareAuthenticator.BuildEmptyExponentRsaCoseKey()
    );
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.UnsupportedAlgorithm);
    return Task.CompletedTask;
  }

  public static Task Malformed_cbor_attestation_object_fails()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] garbageAttestationObject = [0xFF, 0xFF, 0xFF, 0x00, 0x01];

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, garbageAttestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeFalse();
    webAuthnRegistrationResult.WebAuthnFailureReason.ShouldBe(WebAuthnFailureReason.MalformedAttestationObject);
    return Task.CompletedTask;
  }

  public static Task Fmt_packed_with_garbage_attStmt_is_accepted()
  {
    var softwareAuthenticator = new SoftwareAuthenticator();
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] clientDataJson = SoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, Origin);
    byte[] authenticatorData = softwareAuthenticator.BuildAuthenticatorData(WebAuthnRelyingParty.Id, includeAttestedCredentialData: true);
    byte[] attestationObject = SoftwareAuthenticator.BuildAttestationObject(authenticatorData, fmt: "packed", garbageAttStmt: true);

    WebAuthnRegistrationResult webAuthnRegistrationResult = WebAuthnRegistration.Verify(WebAuthnRelyingParty, challenge, clientDataJson, attestationObject, softwareAuthenticator.CredentialId);

    webAuthnRegistrationResult.IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class BuildOptionsJson
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<BuildOptionsJson>();

  private static readonly WebAuthnRelyingParty WebAuthnRelyingParty = new("localhost", "Test RP", []);

  public static Task Includes_hybrid_client_device_hints_without_authenticatorAttachment()
  {
    byte[] challenge = RandomNumberGenerator.GetBytes(32);
    byte[] userHandle = RandomNumberGenerator.GetBytes(16);
    string json = WebAuthnRegistration.BuildOptionsJson(WebAuthnRelyingParty, challenge, userHandle, "user", "User");

    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement root = jsonDocument.RootElement;

    root.TryGetProperty("authenticatorAttachment", out _).ShouldBeFalse();
    root.GetProperty("authenticatorSelection").TryGetProperty("authenticatorAttachment", out _).ShouldBeFalse();

    string[] hints = root.GetProperty("hints").EnumerateArray().Select(e => e.GetString()!).ToArray();
    hints.ShouldContain("client-device");
    hints.ShouldContain("hybrid");
    return Task.CompletedTask;
  }
}
