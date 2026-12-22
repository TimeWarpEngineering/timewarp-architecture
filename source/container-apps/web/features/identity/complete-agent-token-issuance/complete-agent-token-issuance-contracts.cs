#region Purpose
// Endpoint-centric contract for completing an agent access-token issuance ceremony: the agent's
// answer to StartAgentTokenIssuance's challenge, naming which registered key it is proving
// possession of and which scopes it wants on the resulting token.
#endregion

#region Design
// KeyId (base64url SHA-256 of the registered SPKI DER, echoed back from
// CompleteAgentKeyRegistration.Response) is how the server finds the credential — account
// resolution here is credential-handle-based, mirroring CompletePasskeyAuthentication's posture:
// this template never persists a separate "who is asking" identifier, the KeyId IS the lookup key
// (IPrincipalStore.FindCredentialByHandleAsync(CredentialType.AgentKey, ...)).
// Scopes are the CALLER'S request for what the issued token should be able to do — validated against
// AgentScopes.IsKnown by the handler (unknown scope -> 400 invalid_scope, listing the offending
// entries). After the credential lookup and a valid proof, the handler accepts only scopes an
// admin approved (identity:read is always approved). Anything else is 403 unapproved_scope and
// no token is issued. Removing an approval does not revoke a token already issued; tokens last
// 15 minutes by default and the change applies at the next issuance. This contract's own
// Validator only enforces coarse shape (non-empty list, a small count
// ceiling, and a length ceiling per entry), not membership in the known-scope set: format validation
// belongs here, semantic/domain validation (is this a real scope) belongs in the handler/library
// (matches the passkey contracts' documented split for base64url well-formedness vs the handler's
// structural/crypto checks).
// No refresh token: refresh IS re-running this ceremony with a fresh challenge and the same key —
// see IAgentTokenStore's Design region.
// Every field carries a MaximumLength ceiling from day one (see CompleteAgentKeyRegistration's
// Design region for the round-1-lesson rationale): KeyId 256 (a base64url SHA-256 digest is ~43
// chars; 256 is generous headroom, matching StartAgentKeyRegistration's Challenge cap), Challenge
// 256, Signature 1KB, Scopes capped at 16 entries of at most 64 characters each (this task defines
// exactly two known scopes — see AgentScopes — so 16 is deliberately generous headroom for future
// scopes, not a tight bound).
// Scopes rule (round-1 finding M1): a JSON body with "scopes": null overwrites the `= []`
// initializer (System.Text.Json does not enforce non-nullability of List<string>), and
// FluentValidation's default rule-level cascade is Continue — so `.NotEmpty()` recording a failure
// on null does NOT stop `.Must(scopes => scopes.Count <= 16)` from still running and dereferencing
// null, producing an unhandled 500 instead of a 400. Fixed with THREE independent layers, not just
// one, since this exact defect class (104-003's M9) keeps recurring on "the BCL/library call
// throws something other than what a single guard expects": `Cascade(CascadeMode.Stop)` so a failed
// `NotNull()` short-circuits the rest of this rule chain; `NotNull()` itself as an explicit, clearly
// -messaged first check; AND the `Must` predicate is null-safe on its own
// (`scopes is null || scopes.Count <= 16`) so even a future reordering or a cascade-mode change
// elsewhere cannot reintroduce the throw. RuleForEach below already handles a null collection
// gracefully (it simply does not iterate) — confirmed, not assumed, before this fix; no change
// needed there.
// No GetMockResponseFactory — see StartAgentKeyRegistration's Design region.
// [EndpointAllowAnonymous] (task 110): this IS the proof-of-possession request that mints the
// bearer token — nothing to authorize against yet (the token this request produces is what later
// authorizes GetAgentIdentity and other agent-token-protected endpoints).
// Command remarks are the OpenAPI description of what the client signs and sends back.
// ActForPrincipalId (task 409): optional. When set, the token is the agent acting for that human
// (delegation, not impersonation: Response.PrincipalId stays the agent). It needs an approved
// link carrying an unexpired grant, else 403 unapproved_delegation and no token. The token's
// lifetime is cut to the grant expiry. Response.ActingForPrincipalId echoes the subject.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAllowAnonymous("This is the proof-of-possession request that mints the bearer token — nothing to authorize against yet.")]
public static partial class CompleteAgentTokenIssuance
{
  [ApiRoute("api/identity/agent/token", HttpVerb.Post)]
  [Operation
  (
    "agent-token-issuance.complete",
    Description = "Prove possession of an agent key and receive a short-lived bearer token.",
    Details =
      "Completes agent token issuance by returning the signed challenge. The client signs the "
        + "UTF-8 prefix TimeWarp.Identity.AgentKey.Token.v1: followed by the raw challenge bytes from "
        + "`agent-token-issuance.start`, using ECDSA P-256 and SHA-256. It sends back base64url "
        + "KeyId, Challenge, and Signature (RFC 3279 DER) and the requested Scopes. The response "
        + "returns AccessToken, TokenType Bearer, ExpiresInSeconds, Scopes, and PrincipalId. There is "
        + "no refresh token. The agent may request only scopes an admin approved through the "
        + "principal's roles or grants on the principal. identity:read is always allowed. An "
        + "unapproved scope returns 403 naming those scopes and issues no token. Removing an approval "
        + "does not revoke a token already issued (tokens last 15 minutes by default); the change "
        + "applies at the next issuance. Every issued token is bound to the proving key's JWK "
        + "thumbprint (RFC 9449). Authenticated calls must send a DPoP header with claims htm, htu, "
        + "iat, jti, and ath; a missing, stale, replayed, or mismatched proof is 401. To act for a "
        + "linked human, send ActForPrincipalId: the token then carries that human as the subject, "
        + "requests use the human's current permissions limited by the grant on the approved link "
        + "(never credential or link management), and without such a grant the request returns 403 "
        + "unapproved_delegation.",
    Group = "identity"
  )]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The key id returned at registration.")]
    public string KeyId { get; set; } = null!;
    [Description("The challenge exactly as the start request returned it.")]
    public string Challenge { get; set; } = null!;
    [Description("The base64url DER (RFC 3279) ECDSA signature over the signed challenge payload.")]
    public string Signature { get; set; } = null!;
    [Description("The scopes requested for the token (1 to 16 entries).")]
    public List<string> Scopes { get; set; } = [];
    [Description("Optional. The linked human this token acts for; needs an approved link with a live grant.")]
    public PrincipalId? ActForPrincipalId { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.KeyId).NotEmpty().MaximumLength(256);
      RuleFor(command => command.Challenge).NotEmpty().MaximumLength(256);
      RuleFor(command => command.Signature).NotEmpty().MaximumLength(1024);
      RuleFor(command => command.Scopes)
        .Cascade(CascadeMode.Stop)
        .NotNull().WithMessage("Scopes is required.")
        .NotEmpty().WithMessage("Scopes must contain between 1 and 16 entries.")
        .Must(scopes => scopes is null || scopes.Count <= 16).WithMessage("Scopes must contain between 1 and 16 entries.");
      RuleForEach(command => command.Scopes).NotEmpty().MaximumLength(64);
    }
  }

  public sealed class Response
  {
    [Description("The bearer access token.")]
    public string AccessToken { get; }
    [Description("The token type, always Bearer.")]
    public string TokenType { get; }
    [Description("The token lifetime in seconds.")]
    public int ExpiresInSeconds { get; }
    [Description("The scopes requested for the token (1 to 16 entries).")]
    public IReadOnlyList<string> Scopes { get; }
    [Description("The id of the agent principal the token was issued to.")]
    public PrincipalId PrincipalId { get; }
    [Description("The human the token acts for, when ActForPrincipalId was sent.")]
    public PrincipalId? ActingForPrincipalId { get; }

    public Response(
      string accessToken,
      int expiresInSeconds,
      IReadOnlyList<string> scopes,
      PrincipalId principalId,
      PrincipalId? actingForPrincipalId = null)
    {
      AccessToken = Guard.Against.NullOrEmpty(accessToken);
      TokenType = "Bearer";
      ExpiresInSeconds = Guard.Against.NegativeOrZero(expiresInSeconds);
      Scopes = Guard.Against.Null(scopes);

      if (principalId.IsEmpty)
      {
        throw new ArgumentException("PrincipalId cannot be empty.", nameof(principalId));
      }

      PrincipalId = principalId;
      ActingForPrincipalId = actingForPrincipalId;
    }
  }
}
