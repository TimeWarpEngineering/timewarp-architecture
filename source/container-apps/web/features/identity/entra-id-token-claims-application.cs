#region Purpose
// Reads tid/oid/iss plus optional name and preferred_username from an Entra ID token ClaimsPrincipal.
#endregion

#region Design
// Join key is tid+oid, never email/UPN/sub (RFC 219 fork 1). MapInboundClaims is false on the
// named OIDC scheme so JWT names tid/oid/iss are used; schema URI fallbacks cover a mapped token
// if a host re-enables inbound mapping. Issuer pin is checked later against EntraIssuerMaterial.
// TryRead reports the first failing check (missing vs unparsable tid/oid, missing iss) so the
// HTTP adapter can log types-only diagnostics and name the check in the 400 detail.
// PreferredUsername is the preferred_username claim (UPN/email); DisplayName is the name claim.
// Task 250: the credential's Label is the PROVIDER ("Microsoft 365", ProviderLabel) — same rule as
// passkeys (248-001: Label = provider, never the account) — and the account is AccountHint, the
// trimmed preferred_username (null when absent), stored as display-only Credential.AccountHint. It
// is never a join key (that stays tid+oid). DisplayName is not a hint fallback: it names the person,
// not the account, and already lands on Principal.DisplayName. No tokens are stored.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public readonly record struct EntraIdTokenClaims(
  [ExternalId("Microsoft Entra mints the tenant id.")] Guid TenantId,
  [ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid ObjectId,
  string Issuer,
  string? DisplayName,
  string? PreferredUsername = null)
{
  private const string TenantIdClaim = "tid";
  private const string ObjectIdClaim = "oid";
  private const string IssuerClaim = "iss";
  private const string TenantIdSchemaClaim = "http://schemas.microsoft.com/identity/claims/tenantid";
  private const string ObjectIdSchemaClaim = "http://schemas.microsoft.com/identity/claims/objectidentifier";
  private const string NameClaim = "name";
  private const string PreferredUsernameClaim = "preferred_username";
  public const string ProviderLabel = "Microsoft 365";

  public string? AccountHint =>
    string.IsNullOrWhiteSpace(PreferredUsername) ? null : PreferredUsername.Trim();

  public static bool TryRead
  (
    ClaimsPrincipal claimsPrincipal,
    out EntraIdTokenClaims entraIdTokenClaims,
    out EntraIdTokenClaimReadFailure entraIdTokenClaimReadFailure
  )
  {
    ArgumentNullException.ThrowIfNull(claimsPrincipal);
    entraIdTokenClaims = default;
    entraIdTokenClaimReadFailure = EntraIdTokenClaimReadFailure.None;

    string? tenantText = FirstClaim(claimsPrincipal, TenantIdClaim, TenantIdSchemaClaim);
    if (string.IsNullOrWhiteSpace(tenantText))
    {
      entraIdTokenClaimReadFailure = EntraIdTokenClaimReadFailure.MissingTenantId;
      return false;
    }

    if (!Guid.TryParse(tenantText, out Guid tenantId))
    {
      entraIdTokenClaimReadFailure = EntraIdTokenClaimReadFailure.UnparsableTenantId;
      return false;
    }

    string? objectText = FirstClaim(claimsPrincipal, ObjectIdClaim, ObjectIdSchemaClaim);
    if (string.IsNullOrWhiteSpace(objectText))
    {
      entraIdTokenClaimReadFailure = EntraIdTokenClaimReadFailure.MissingObjectId;
      return false;
    }

    if (!Guid.TryParse(objectText, out Guid objectId))
    {
      entraIdTokenClaimReadFailure = EntraIdTokenClaimReadFailure.UnparsableObjectId;
      return false;
    }

    string? issuer = FirstClaim(claimsPrincipal, IssuerClaim);
    if (string.IsNullOrWhiteSpace(issuer))
    {
      entraIdTokenClaimReadFailure = EntraIdTokenClaimReadFailure.MissingIssuer;
      return false;
    }

    string? displayName = FirstClaim(claimsPrincipal, NameClaim);
    string? preferredUsername = FirstClaim(claimsPrincipal, PreferredUsernameClaim);
    entraIdTokenClaims = new EntraIdTokenClaims(tenantId, objectId, issuer.Trim(), displayName, preferredUsername);
    return true;
  }

  private static string? FirstClaim(ClaimsPrincipal claimsPrincipal, string claimType, string? alternateClaimType = null)
  {
    string? value = claimsPrincipal.FindFirst(claimType)?.Value;
    if (!string.IsNullOrWhiteSpace(value))
    {
      return value;
    }

    return alternateClaimType is null ? null : claimsPrincipal.FindFirst(alternateClaimType)?.Value;
  }
}
