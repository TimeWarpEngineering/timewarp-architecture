#region Purpose
// Named PublicKeyCredentialCreationOptionsJSON for WebAuthn registration.
#endregion

#region Design
// Property order matches the anonymous object BuildOptionsJson used to serialize. A property
// cannot share its nested type's name, so those three names take a Creation prefix and still
// end with the type stem. JsonPropertyName keeps the browser keys rp, user, and
// authenticatorSelection. Nested types stay here so the JsonSerializerContext property names
// do not collide with these types.
#endregion

namespace TimeWarp.Identity;

internal sealed class WebAuthnCreationOptions
{
  public required string Challenge { get; init; }

  [JsonPropertyName("rp")]
  public required RelyingParty CreationRelyingParty { get; init; }

  [JsonPropertyName("user")]
  public required UserIdentity CreationUserIdentity { get; init; }

  public required PubKeyCredParam[] PubKeyCredParams { get; init; }

  [JsonPropertyName("authenticatorSelection")]
  public required AuthenticatorSelectionCriteria CreationAuthenticatorSelectionCriteria { get; init; }

  public required string[] Hints { get; init; }

  public required string Attestation { get; init; }

  public required int Timeout { get; init; }

  internal sealed class RelyingParty
  {
    public required string Id { get; init; }

    public required string Name { get; init; }
  }

  internal sealed class UserIdentity
  {
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string DisplayName { get; init; }
  }

  internal sealed class PubKeyCredParam
  {
    public required string Type { get; init; }

    public required int Alg { get; init; }
  }

  internal sealed class AuthenticatorSelectionCriteria
  {
    public required string ResidentKey { get; init; }

    public required string UserVerification { get; init; }
  }
}
