#region Purpose
// Endpoint-centric contract for completing an agent public-key registration ceremony: the agent's
// answer to StartAgentKeyRegistration's challenge.
#endregion

#region Design
// PublicKey is base64url SPKI DER (ECDSA P-256 only — task 104-004 §1); Challenge travels back
// verbatim (see StartAgentKeyRegistration's Design region); Signature is DER (Rfc3279DerSequence)
// over UTF8("TimeWarp.Identity.AgentKey.Register.v1:") ‖ challenge. Nickname (renamed from Label, task 248-001) is an optional
// caller-supplied name for the credential (e.g. "prod-worker-3") — cosmetic only, never used for
// lookup (KeyId, server-computed, is the lookup key). WIRE BREAK (248-001, pre-1.0): the JSON member
// is now `nickname`; a client still sending `label` gets no error (unknown members are ignored) but
// its name is dropped. No alias shim — the in-repo agent CLI (tools/agent-identity-cli) moved in the
// same commit; external clients update the field name.
// Every field carries a MaximumLength ceiling from day one (104-003's round-1 review — finding M4 —
// caught the passkey contracts shipping without these; this task starts with them): PublicKey 2KB
// (SPKI DER for P-256 is ~91 bytes; 2KB is a coarse DoS-shaped ceiling, matching AgentPublicKey's own
// internal MaxSpkiLength guard, not a realistic-size estimate), Challenge 256 (32 raw bytes
// base64url-encodes to ~43 chars), Signature 1KB (a DER ECDSA signature over a P-256 curve is at
// most ~72 bytes; 1KB is generous headroom), Nickname 64.
// Response returns KeyId (base64url SHA-256 of the exact registered SPKI bytes) — the agent MUST
// save this and resend it in CompleteAgentTokenIssuance.Command.KeyId; there is no
// find-by-public-key shortcut at token time (see CompleteAgentTokenIssuance's Design region).
// No GetMockResponseFactory — see StartAgentKeyRegistration's Design region.
// [EndpointAllowAnonymous] (task 110): this IS the request that mints the agent's Principal on
// success — no sponsor, no prior session to authorize against (task 104-004 requirement: no human
// sponsor required at registration).
// Command remarks are the OpenAPI description of what the client signs and sends back.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAllowAnonymous("This is the request that mints the agent's Principal on success — no human sponsor or prior session required by design.")]
public static partial class CompleteAgentKeyRegistration
{
  [ApiRoute("api/identity/agent/register", HttpVerb.Post)]
  [Operation
  (
    "agent-key-registration.complete",
    Description = "Complete agent key registration and create the agent's principal.",
    Details =
      "Completes agent key registration by returning the signed challenge. The client signs the "
        + "UTF-8 prefix TimeWarp.Identity.AgentKey.Register.v1: followed by the raw challenge bytes "
        + "from `agent-key-registration.start`, using ECDSA P-256 and SHA-256. It sends back "
        + "base64url PublicKey (SPKI), Challenge, and Signature (RFC 3279 DER). The response returns "
        + "PrincipalId and KeyId.",
    Group = "identity"
  )]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The base64url SPKI DER public key (ECDSA P-256).")]
    public string PublicKey { get; set; } = null!;
    [Description("The challenge exactly as the start request returned it.")]
    public string Challenge { get; set; } = null!;
    [Description("The base64url DER (RFC 3279) ECDSA signature over the signed challenge payload.")]
    public string Signature { get; set; } = null!;
    [Description("Optional display name for the credential, or null.")]
    public string? Nickname { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.PublicKey).NotEmpty().MaximumLength(2 * 1024);
      RuleFor(command => command.Challenge).NotEmpty().MaximumLength(256);
      RuleFor(command => command.Signature).NotEmpty().MaximumLength(1024);
      RuleFor(command => command.Nickname).MaximumLength(Credential.MaxNicknameLength);
    }
  }

  public sealed class Response
  {
    [Description("The id of the newly created agent principal.")]
    public PrincipalId PrincipalId { get; }
    [Description("The server-computed base64url SHA-256 of the registered public key bytes; send it when requesting a token.")]
    public string KeyId { get; }

    public Response(PrincipalId principalId, string keyId)
    {
      if (principalId.IsEmpty)
      {
        throw new ArgumentException("PrincipalId cannot be empty.", nameof(principalId));
      }

      PrincipalId = principalId;
      KeyId = Guard.Against.NullOrEmpty(keyId);
    }
  }
}
