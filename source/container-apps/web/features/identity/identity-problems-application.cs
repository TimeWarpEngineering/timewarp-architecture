#region Purpose
// Shared SharedProblemDetails factories for identity application handlers — pure problem data only.
#endregion

#region Design
// Extracted from private static factories duplicated across identity handlers (task 131-002 /
// parent 131 F-006). Title/Status/Detail strings are copied VERBATIM from the prior per-handler
// factories — no wording "improvements." Parameterized only where intentional variants already
// existed (MalformedPayload field list, ChallengeInvalid ceremony label, CredentialAlreadyRegistered
// credential kind, VerificationFailed title prefix
// + reason). Unique single-consumer problems
// (AuthenticationFailed, IssuanceFailed, revoke set, GetAgentIdentity Unauthorized) live here too
// so every identity handler returns problems from one place.
// public static so web-server identity endpoints (same Identity slice, different assembly) can
// write the same problems. Not a surface for other product slices (TWA0009 still applies).
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public static class IdentityProblems
{
  public const string UnauthenticatedType = "urn:timewarp:problem:unauthenticated";

  public static SharedProblemDetails Unauthenticated() => new()
  {
    Type = UnauthenticatedType,
    Title = "Unauthenticated",
    Status = 401,
    Detail = "No authenticated principal."
  };

  public static SharedProblemDetails Unauthorized() => new()
  {
    Title = "Unauthorized",
    Status = 401,
    Detail = "A valid agent bearer token is required."
  };

  public static SharedProblemDetails MalformedPayload(string fields) => new()
  {
    Title = "Malformed request",
    Status = 400,
    Detail = $"{fields} must be valid base64url."
  };

  public static SharedProblemDetails ChallengeInvalid(string ceremonyLabel) => new()
  {
    Title = "Challenge invalid",
    Status = 400,
    Detail = $"The {ceremonyLabel} challenge is unknown, expired, or already used."
  };

  public static SharedProblemDetails CredentialAlreadyRegistered(string kind) => new()
  {
    Title = "Credential already registered",
    Status = 409,
    Detail = $"This {kind} is already registered to an account."
  };

  public static SharedProblemDetails PasskeyRegistrationVerificationFailed(WebAuthnFailureReason webAuthnFailureReason) => new()
  {
    Title = "Passkey registration verification failed",
    Status = 400,
    Detail = $"Verification failed: {webAuthnFailureReason}."
  };

  public static SharedProblemDetails AgentKeyRegistrationVerificationFailed(AgentKeyFailureReason agentKeyFailureReason) => new()
  {
    Title = "Agent key registration verification failed",
    Status = 400,
    Detail = $"Verification failed: {agentKeyFailureReason}."
  };

  public static SharedProblemDetails InvalidPublicKey() => new()
  {
    Title = "Invalid public key",
    Status = 400,
    Detail = "PublicKey must be a well-formed ECDSA P-256 SubjectPublicKeyInfo (DER)."
  };

  public static SharedProblemDetails AuthenticationFailed() => new()
  {
    Title = "Authentication failed",
    Status = 400,
    Detail = "The passkey could not be verified."
  };

  public const string AccountLockedType = "urn:timewarp:problem:account-locked";

  public static SharedProblemDetails Quarantined() => new()
  {
    Type = AccountLockedType,
    Title = "Account locked",
    Status = 403,
    Detail = "This account is locked. Contact an administrator."
  };

  public static SharedProblemDetails InvalidScope(IReadOnlyCollection<string> unknownScopes) => new()
  {
    Title = "invalid_scope",
    Status = 400,
    Detail = $"Unknown scope(s): {string.Join(", ", unknownScopes)}."
  };

  public static SharedProblemDetails UnapprovedScope(IReadOnlyCollection<string> unapprovedScopes) => new()
  {
    Title = "unapproved_scope",
    Status = 403,
    Detail = $"Unapproved scope(s): {string.Join(", ", unapprovedScopes)}."
  };

  public static SharedProblemDetails UnapprovedDelegation() => new()
  {
    Title = "unapproved_delegation",
    Status = 403,
    Detail = "This agent has no approved link with a live grant to act for that principal."
  };

  public static SharedProblemDetails IssuanceFailed() => new()
  {
    Title = "Token issuance failed",
    Status = 400,
    Detail = "The agent key could not be verified."
  };

  public static SharedProblemDetails NotFound() => new()
  {
    Title = "Credential not found",
    Status = 404,
    Detail = "No such credential."
  };

  public static SharedProblemDetails AlreadyRevoked() => new()
  {
    Title = "Credential already revoked",
    Status = 409,
    Detail = "This credential has already been revoked."
  };

  public static SharedProblemDetails LastCredential() => new()
  {
    Title = "Cannot revoke last credential",
    Status = 409,
    Detail = "Revoking this credential would leave the account with no way to authenticate."
  };

  public static SharedProblemDetails TooMuchContention() => new()
  {
    Title = "Too much contention",
    Status = 409,
    Detail = "The credential could not be revoked due to concurrent updates. Try again."
  };

  public static SharedProblemDetails InvalidEntraToken(EntraIdTokenClaimReadFailure entraIdTokenClaimReadFailure) =>
    entraIdTokenClaimReadFailure switch
    {
      EntraIdTokenClaimReadFailure.MissingTenantId =>
        CreateInvalidEntraToken("The Entra ID token is missing the tid claim."),
      EntraIdTokenClaimReadFailure.UnparsableTenantId =>
        CreateInvalidEntraToken("The Entra ID token tid claim is unparsable."),
      EntraIdTokenClaimReadFailure.MissingObjectId =>
        CreateInvalidEntraToken("The Entra ID token is missing the oid claim."),
      EntraIdTokenClaimReadFailure.UnparsableObjectId =>
        CreateInvalidEntraToken("The Entra ID token oid claim is unparsable."),
      EntraIdTokenClaimReadFailure.MissingIssuer =>
        CreateInvalidEntraToken("The Entra ID token is missing the iss claim."),
      EntraIdTokenClaimReadFailure.None =>
        throw new ArgumentOutOfRangeException(nameof(entraIdTokenClaimReadFailure), entraIdTokenClaimReadFailure, "A successful read has no invalid-token problem."),
      _ =>
        throw new ArgumentOutOfRangeException(nameof(entraIdTokenClaimReadFailure), entraIdTokenClaimReadFailure, "Unknown Entra claim-read failure.")
    };

  public static SharedProblemDetails InvalidEntraTokenMissingPrincipal() =>
    CreateInvalidEntraToken("The Entra ID token principal is missing.");

  public static SharedProblemDetails InvalidEntraTokenIssuerMismatch() =>
    CreateInvalidEntraToken("The Entra ID token issuer does not match the tenant.");

  private static SharedProblemDetails CreateInvalidEntraToken(string detail) => new()
  {
    Title = "Invalid Entra token",
    Status = 400,
    Detail = detail
  };

  public const string UntrustedTenantType = "urn:timewarp:problem:untrusted-tenant";

  public static SharedProblemDetails UntrustedTenant() => new()
  {
    Type = UntrustedTenantType,
    Title = "Untrusted tenant",
    Status = 403,
    Detail = "This Microsoft Entra tenant is not trusted for sign-in."
  };

  public static SharedProblemDetails BootstrapNotAllowed() => new()
  {
    Title = "Bootstrap not allowed",
    Status = 403,
    Detail = "No existing account is linked to this Microsoft 365 identity, and bootstrap is disabled."
  };

  public const string EntraCredentialRevokedType = "urn:timewarp:problem:entra-credential-revoked";

  public static SharedProblemDetails EntraCredentialRevoked() => new()
  {
    Type = EntraCredentialRevokedType,
    Title = "Entra credential revoked",
    Status = 403,
    Detail = "This Microsoft 365 identity is no longer active."
  };

  public static SharedProblemDetails InvalidEntraMode() => new()
  {
    Title = "Invalid Entra challenge mode",
    Status = 400,
    Detail = "mode must be link or bootstrap."
  };

  public const string SignInDisabledType = "urn:timewarp:problem:sign-in-disabled";

  public static SharedProblemDetails SignInDisabled() => new()
  {
    Type = SignInDisabledType,
    Title = "Sign-in disabled",
    Status = 403,
    Detail = "Microsoft 365 sign-in is not offered."
  };

  public const string PasskeyRegistrationClosedType = "https://timewarp.software/problems/passkey-registration-closed";

  public static SharedProblemDetails PasskeyRegistrationClosed() => new()
  {
    Type = PasskeyRegistrationClosedType,
    Title = "Registration closed",
    Status = 403,
    Detail = "New passkey accounts are not being accepted."
  };

  public const string PasskeyAdministratorsOnlyType = "https://timewarp.software/problems/passkey-administrators-only";

  public static SharedProblemDetails PasskeyAdministratorsOnly() => new()
  {
    Type = PasskeyAdministratorsOnlyType,
    Title = "Passkeys are for administrators",
    Status = 403,
    Detail = "Only an administrator may add a passkey on this site."
  };

  public const string PasskeySignInAdministratorsOnlyType = "https://timewarp.software/problems/passkey-sign-in-administrators-only";

  public static SharedProblemDetails PasskeySignInAdministratorsOnly() => new()
  {
    Type = PasskeySignInAdministratorsOnlyType,
    Title = "Sign in with Microsoft 365",
    Status = 403,
    Detail = "Passkey sign-in is for administrators on this site. Sign in with Microsoft 365."
  };

  public const string CredentialAlreadyOnAccountType = "urn:timewarp:problem:credential-already-on-account";

  public static SharedProblemDetails AlreadyOnThisAccount(string kind) => new()
  {
    Type = CredentialAlreadyOnAccountType,
    Title = "Already on this account",
    Status = 409,
    Detail = $"This {kind} is already on this account."
  };

  public const string AccountMergedType = "urn:timewarp:problem:account-merged";

  public static SharedProblemDetails AccountMerged() => new()
  {
    Type = AccountMergedType,
    Title = "Account merged",
    Status = 409,
    Detail = "This account was merged into another account. Use the surviving account."
  };

  public static SharedProblemDetails AccountNotMergeable() => new()
  {
    Title = "Account cannot be merged",
    Status = 403,
    Detail = "Only active human accounts can merge. Agent and service accounts cannot merge."
  };

  public const string EntraMergeExpiredType = "urn:timewarp:problem:entra-merge-expired";

  public static SharedProblemDetails EntraMergeExpired() => new()
  {
    Type = EntraMergeExpiredType,
    Title = "Microsoft 365 confirmation expired",
    Status = 400,
    Detail = "This confirmation expired. Click Link Microsoft 365 again."
  };

  public const string EntraOwnerChangedType = "urn:timewarp:problem:entra-owner-changed";

  public static SharedProblemDetails EntraOwnerChanged() => new()
  {
    Type = EntraOwnerChangedType,
    Title = "Microsoft 365 account ownership changed",
    Status = 409,
    Detail = "The linked account changed. Check your accounts and click Link Microsoft 365 again."
  };

  public static SharedProblemDetails EntraChoiceExpired() => new()
  {
    Title = "Microsoft 365 session expired",
    Status = 400,
    Detail = "Session expired, sign in with Microsoft 365 again."
  };
}
