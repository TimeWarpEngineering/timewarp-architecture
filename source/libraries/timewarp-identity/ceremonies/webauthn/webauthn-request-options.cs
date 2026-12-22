#region Purpose
// Named PublicKeyCredentialRequestOptionsJSON for WebAuthn authentication.
#endregion

#region Design
// allowCredentials stays an empty array. The element type exists so the source generator can
// describe the array. Property order and camelCase names match the anonymous object
// BuildOptionsJson used to serialize.
#endregion

namespace TimeWarp.Identity;

internal sealed class WebAuthnRequestOptions
{
  public required string Challenge { get; init; }

  public required string RpId { get; init; }

  public required AllowCredential[] AllowCredentials { get; init; }

  public required string UserVerification { get; init; }

  public required string[] Hints { get; init; }

  public required int Timeout { get; init; }

  internal sealed class AllowCredential
  {
    public required string Type { get; init; }

    public required string Id { get; init; }
  }
}
