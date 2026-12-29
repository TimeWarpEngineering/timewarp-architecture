#region Purpose
// Validated Entra claims held between the OIDC ticket and the bootstrap or merge decision.
#endregion

#region Design
// Short-lived, single-use. The OIDC ticket already proved tid/oid/iss; this is not a second
// token validation. Destination is the post-choice local path (LocalReturnUrl.Sanitize).
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class ParkedEntraClaims
{
  public ParkedEntraClaims(EntraIdTokenClaims entraIdTokenClaims, string destination)
  {
    EntraIdTokenClaims = entraIdTokenClaims;
    Destination = destination;
  }

  public EntraIdTokenClaims EntraIdTokenClaims { get; }
  public PrincipalId? CallerPrincipalId { get; init; }
  public PrincipalId? OwnerPrincipalId { get; init; }
  public string Destination { get; }
}
