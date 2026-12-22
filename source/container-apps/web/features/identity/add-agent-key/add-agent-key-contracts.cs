#region Purpose
// Endpoint-centric contract for attaching an additional agent public key to the CALLER's existing
// principal — task 104-005's "add credential" requirement, the agent-key analog of AddPasskey; also
// how agent key ROTATION works (add the new key, then RevokeCredential the old one).
#endregion

#region Design
// Shape mirrors CompleteAgentKeyRegistration exactly (same three base64url fields plus Nickname —
// renamed from Label in task 248-001 so the user's name never masquerades as a provider label — same
// size caps — see that contract's Design region for the byte-size rationale and the `label` →
// `nickname` wire-break note, which applies here too). The key difference is
// authentication and audience: CompleteAgentKeyRegistration is anonymous and mints a brand-new
// Principal (no sponsor required, by design); this command is authenticated ([EndpointAuthorize],
// PermissionIds.CredentialManageSelf — an agent token needs the credential:manage scope expanded
// via AgentScopePermissionSeed) and attaches to the CALLER's EXISTING principal — the
// handler sources the principal id from ICurrentPrincipalAccessor and never calls Principal.Create.
// The command does not name its caller (see GetCredentials' Design region).
// Reuses StartAgentKeyRegistration's existing ANONYMOUS challenge-minting endpoint (same rationale as
// AddPasskey's Design region — the Start endpoint is side-effect-free, so an authenticated caller
// reusing it introduces no new security surface; the sensitive half is this command's handler).
// Response returns the new CredentialId AND KeyId (server-computed SHA-256 of the registered SPKI
// bytes, same as CompleteAgentKeyRegistration's Response) — the agent needs KeyId to later request a
// bearer token for this specific key via CompleteAgentTokenIssuance, exactly as it would for its
// first key.
// [EndpointAuthorize] (task 182-006): PermissionIds.CredentialManageSelf dual scheme — see
// GetCredentials' Design region.
// AddAgentKey: No GetMockResponseFactory — same rationale as CompleteAgentKeyRegistration/
// StartAgentKeyRegistration: a real ceremony cannot be meaningfully mocked without a real keypair
// to answer it.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.CredentialManageSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.AgentToken
)]
public static partial class AddAgentKey
{
  [ApiRoute("api/identity/credentials/agent-key", HttpVerb.Post)]
  [Operation("agent-keys.add", Description = "Attach an additional agent public key to the caller's principal.", Group = "identity")]
  public sealed partial class Command : IAuthApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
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
    [Description("The id of the newly registered credential.")]
    public CredentialId CredentialId { get; }
    [Description("The server-computed base64url SHA-256 of the registered public key bytes.")]
    public string KeyId { get; }

    public Response(CredentialId credentialId, string keyId)
    {
      if (credentialId.IsEmpty)
      {
        throw new ArgumentException("CredentialId cannot be empty.", nameof(credentialId));
      }

      CredentialId = credentialId;
      KeyId = Guard.Against.NullOrEmpty(keyId);
    }
  }

}
