#region Purpose
// Bearer-token AuthenticationHandler for the agent-token scheme: validates the Authorization header
// against IAgentTokenStore and populates HttpContext.User with the resulting claims.
#endregion

#region Design
// No header -> NoResult() (this scheme simply does not apply; lets another scheme, or an anonymous
// endpoint, proceed). A header present but not a well-formed "Bearer <token>" -> also NoResult()
// (standard ASP.NET Core convention for a scheme that does not recognize the credential shape it was
// handed — mirrors how the built-in bearer/JWT handlers behave). A well-formed Bearer header whose
// token IAgentTokenStore.Validate rejects (unknown/garbage/expired) -> Fail(): this scheme DID
// attempt to authenticate and failed.
// Quarantine mapping (task 104-004 §6, contrasted with issuance's 403 — see
// CompleteAgentTokenIssuance.Handler's Design region for the full rationale): here, at bearer
// VALIDATION time, an inactive/missing principal is a SILENT Fail() -> 401, the same generic
// unauthenticated outcome as an unknown or garbage token. This is deliberate, not an oversight: a
// caller presenting an old bearer token has proven nothing fresh (unlike a token-issuance ceremony,
// which requires a fresh signature over a one-time challenge) — a distinguishable 403 here would let
// a caller holding a merely-stolen/leaked token (no private key needed) learn "this principal is
// quarantined" without ever having proven possession of anything. The quarantine cutoff still takes
// effect immediately for every already-issued token — but THIS METHOD is what delivers that (the
// explicit PrincipalStore.GetPrincipalAsync + principal.IsActive check below, AFTER
// TokenStore.Validate succeeds), NOT IAgentTokenStore itself (round-1 finding M2 corrected a prior
// version of this paragraph and of IAgentTokenStore's own Design region, both of which wrongly
// attributed the principal re-read to Validate — that port has no IPrincipalStore access and never
// did; see IAgentTokenStore's Design region for the full, corrected division of responsibility). It
// just surfaces as "unauthenticated," not "forbidden," here.
// WWW-Authenticate/RFC 6750 §3.1: HandleChallengeAsync emits a bare "Bearer" challenge when no
// credential was ever presented (TokenWasPresented false), and "Bearer error=\"invalid_token\""
// when a Bearer credential WAS presented but rejected — RFC 6750 reserves the error/error_description
// parameters for the latter case, so a request with no Authorization header at all gets the bare
// challenge form. TokenWasPresented is instance (not static) state set during HandleAuthenticateAsync
// and read during HandleChallengeAsync — safe because ASP.NET Core's authentication middleware
// resolves a fresh handler instance per request via the scheme's handler factory.
// HandleForbiddenAsync (403, "insufficient_scope") is reached only when authentication SUCCEEDED but
// RequireClaim(ScopeClaimType, ...) failed — a valid, active-principal token that simply lacks the
// scope the endpoint's policy requires (see Agent_Protected_Endpoint_Tests's demo:invoke-only-token
// case for the exercised vector).
// Both challenge/forbidden responses write an RFC 7807 problem+json body via
// ContractSerializationDefaults — the same seam options every other identity response uses — rather
// than ASP.NET's bare-status-code default, so a bearer failure is machine-readable like every other
// identity error in this feature (task requirement: "Machine-readable errors").
// Last-used on the per-request path (task 248-002, decided: YES, coalesced): after Validate, the
// principal-liveness check, the credential-liveness check, and DPoP succeed, the handler calls
// CredentialUsageRecorder.RecordCoalescedAsync with grant.CredentialId. It writes at most once
// per credential per CredentialUsageRecorder.DefaultCoalesceInterval (5 minutes) per process;
// every other request in that window is a dictionary lookup, no store round-trip — the hot path
// stays read-mostly. The stamp is advisory: a lost version race (concurrent revoke) is dropped,
// never retried, and never turns a valid bearer into a 401. Ordering: after liveness and proof,
// so a quarantined principal, a revoked key, or a missing proof never stamps the key as "used".
// Credential liveness (task 603): after the principal check the handler also re-reads the
// credential the token was issued from (grant.CredentialId) and Fails -> 401 when it is missing or
// revoked. Without it a revoked key's tokens lived to natural expiry, so neither RevokeCredential
// nor a linked human's RevokeAgentHumanLink (RevokeAgentKeys) could stop an agent holding a leaked
// token. Same silent-401 posture as quarantine. Missing fails closed: on this host every token is
// issued by CompleteAgentTokenIssuance from a stored credential, and credentials are soft-revoked,
// never deleted. Cost: one credential read per bearer request, beside the principal read.
// DPoP: every grant carries ConfirmationThumbprint. After Validate and the credential liveness
// check, the handler requires a DPoP header whose jwk thumbprint matches, signed over method,
// htu, iat, jti, and ath. Missing, stale, replayed, or mismatched proofs Fail with DpopFailed so
// the challenge is DPoP error=invalid_dpop_proof, not Bearer invalid_token. Garbage tokens and
// revoked credentials still get the Bearer invalid_token challenge — the handler never reached
// the proof, or never learned they were bound. A revoked key does not consume a DPoP jti.
// Scheme: "Authorization: DPoP <token>" (RFC 9449 §7.1) and "Authorization: Bearer <token>" are
// both accepted. Every agent token is bound, so the DPoP header is what proves possession; the
// scheme word carries no extra meaning here, and Bearer stays for clients written before binding.
// Expected htu: PublicRequestOrigin.Resolve(Request) plus Request.Path, not Request.Scheme and
// Request.Host. Behind the YARP ingress those are the internal hop, while the client signs the
// public URL it called; the ingress forwards that origin on X-Forwarded-Proto/-Host. A refused
// forwarded host (Resolve returns null) fails the proof. Trusting those headers here is safe: htu
// only pins a proof to one target, and the proof is still signed, bound to ath, and single-use.
// Delegation (task 409): a token issued with ActForPrincipalId carries grant.AgentTokenDelegation. After
// DPoP the handler re-reads the delegation by id (IAgentDelegationSource.GetActiveAsync) and
// Fails -> 401 unless it is still live (approved link, grant present and unexpired) and names the
// same actor and subject, and unless the subject principal is still active. Same silent-401
// posture as quarantine: an old token proves nothing fresh. The ticket keeps the principal-id
// claim as the agent (the actor: no impersonation) and adds the subject and delegation-id claims
// that RequestCallerResolver reads. The link's last delegated use is stamped (coalesced by the
// source). Every delegated request also tags the current Activity (enduser.id = subject,
// timewarp.actor.principal_id, timewarp.delegation.id) and writes one structured log line, so
// traces and logs record actor and subject for every change made under delegation.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

internal sealed partial class AgentTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
  private readonly IAgentTokenStore AgentTokenStore;
  private readonly IPrincipalStore PrincipalStore;
  private readonly CredentialUsageRecorder CredentialUsageRecorder;
  private readonly IDpopReplayStore DpopReplayStore;
  private readonly IAgentDelegationSource AgentDelegationSource;
  private bool TokenWasPresented;
  private bool DpopFailed;

  public AgentTokenAuthenticationHandler
  (
    IOptionsMonitor<AuthenticationSchemeOptions> optionsMonitor,
    ILoggerFactory loggerFactory,
    UrlEncoder urlEncoder,
    IAgentTokenStore agentTokenStore,
    IPrincipalStore principalStore,
    CredentialUsageRecorder credentialUsageRecorder,
    IDpopReplayStore dpopReplayStore,
    IAgentDelegationSource agentDelegationSource
  ) : base(optionsMonitor, loggerFactory, urlEncoder)
  {
    AgentTokenStore = agentTokenStore;
    PrincipalStore = principalStore;
    CredentialUsageRecorder = credentialUsageRecorder;
    DpopReplayStore = dpopReplayStore;
    AgentDelegationSource = agentDelegationSource;
  }

  protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    string? authorizationHeader = Request.Headers.Authorization.FirstOrDefault();
    if (string.IsNullOrEmpty(authorizationHeader))
    {
      return AuthenticateResult.NoResult();
    }

    if (!AuthenticationHeaderValue.TryParse(authorizationHeader, out AuthenticationHeaderValue? authenticationHeaderValue)
      || !IsAgentTokenScheme(authenticationHeaderValue.Scheme)
      || string.IsNullOrEmpty(authenticationHeaderValue.Parameter))
    {
      return AuthenticateResult.NoResult();
    }

    TokenWasPresented = true;
    string token = authenticationHeaderValue.Parameter;

    AgentTokenGrant? agentTokenGrant = AgentTokenStore.Validate(token);
    if (agentTokenGrant is null)
    {
      return AuthenticateResult.Fail("Invalid or expired token.");
    }

    Principal? principal = await PrincipalStore.GetPrincipalAsync(agentTokenGrant.PrincipalId, Context.RequestAborted);
    if (principal?.IsActive != true)
    {
      return AuthenticateResult.Fail("Principal not found or inactive.");
    }

    Credential? credential = await PrincipalStore.GetCredentialAsync(agentTokenGrant.CredentialId, Context.RequestAborted);
    if (credential?.IsRevoked != false)
    {
      return AuthenticateResult.Fail("Issuing credential not found or revoked.");
    }

    if (!TryValidateDpop(token, agentTokenGrant.ConfirmationThumbprint))
    {
      DpopFailed = true;
      return AuthenticateResult.Fail("Invalid DPoP proof.");
    }

    AgentDelegation? agentDelegation = null;
    if (agentTokenGrant.AgentTokenDelegation is { } agentTokenDelegation)
    {
      agentDelegation = await AgentDelegationSource.GetActiveAsync(agentTokenDelegation.DelegationId, Context.RequestAborted);
      if (agentDelegation is null
        || agentDelegation.ActorPrincipalId != agentTokenGrant.PrincipalId
        || agentDelegation.SubjectPrincipalId != agentTokenDelegation.SubjectPrincipalId)
      {
        return AuthenticateResult.Fail("Delegation not found, expired, or revoked.");
      }

      Principal? subjectPrincipal = await PrincipalStore.GetPrincipalAsync(agentTokenDelegation.SubjectPrincipalId, Context.RequestAborted);
      if (subjectPrincipal?.IsActive != true)
      {
        return AuthenticateResult.Fail("Delegating principal not found or inactive.");
      }
    }

    await CredentialUsageRecorder.RecordCoalescedAsync(PrincipalStore, agentTokenGrant.CredentialId, Context.RequestAborted);

    List<Claim> claims = [new Claim(IdentitySessionDefaults.PrincipalIdClaimType, agentTokenGrant.PrincipalId.Value.ToString())];
    claims.AddRange(agentTokenGrant.Scopes.Select(scope => new Claim(AgentTokenDefaults.ScopeClaimType, scope)));
    if (agentDelegation is not null)
    {
      claims.Add(new Claim(AgentTokenDefaults.SubjectPrincipalIdClaimType, agentDelegation.SubjectPrincipalId.Value.ToString()));
      claims.Add(new Claim(AgentTokenDefaults.DelegationIdClaimType, agentDelegation.DelegationId.Value.ToString()));
      await AgentDelegationSource.RecordUseAsync(agentDelegation, Context.RequestAborted);
      RecordDelegatedRequest(agentDelegation);
    }

    var claimsIdentity = new ClaimsIdentity(claims, AgentTokenDefaults.Scheme);
    var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);
    var authenticationTicket = new AuthenticationTicket(claimsPrincipal, AgentTokenDefaults.Scheme);

#if (tenancy)
    Context.RequestServices.GetRequiredService<TenantContext>().BindGrant(agentTokenGrant.OrganizationId);
#endif
    return AuthenticateResult.Success(authenticationTicket);
  }

  protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
  {
    await base.HandleChallengeAsync(properties).ConfigureAwait(false);
    Response.StatusCode = StatusCodes.Status401Unauthorized;
    Response.Headers.WWWAuthenticate = DpopFailed
      ? DPoPProof.WwwAuthenticateInvalidProof
      : TokenWasPresented ? "Bearer error=\"invalid_token\"" : "Bearer";
    Response.ContentType = "application/problem+json";

    var sharedProblemDetails = new SharedProblemDetails
    {
      Title = "Unauthorized",
      Status = StatusCodes.Status401Unauthorized,
      Detail = DpopFailed
        ? "A valid DPoP proof is required."
        : "A valid agent bearer token is required."
    };

    await Response.WriteAsync(JsonSerializer.Serialize(sharedProblemDetails, ContractSerializationDefaults.JsonSerializerOptions)).ConfigureAwait(false);
  }

  protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
  {
    await base.HandleForbiddenAsync(properties).ConfigureAwait(false);
    Response.StatusCode = StatusCodes.Status403Forbidden;
    Response.Headers.WWWAuthenticate = "Bearer error=\"insufficient_scope\"";
    Response.ContentType = "application/problem+json";

    var sharedProblemDetails = new SharedProblemDetails
    {
      Title = "Forbidden",
      Status = StatusCodes.Status403Forbidden,
      Detail = "The token does not carry the required scope."
    };

    await Response.WriteAsync(JsonSerializer.Serialize(sharedProblemDetails, ContractSerializationDefaults.JsonSerializerOptions)).ConfigureAwait(false);
  }

  private void RecordDelegatedRequest(AgentDelegation agentDelegation)
  {
    System.Diagnostics.Activity? activity = System.Diagnostics.Activity.Current;
    activity?.SetTag("enduser.id", agentDelegation.SubjectPrincipalId.Value.ToString());
    activity?.SetTag("timewarp.actor.principal_id", agentDelegation.ActorPrincipalId.Value.ToString());
    activity?.SetTag("timewarp.delegation.id", agentDelegation.DelegationId.Value.ToString());
    LogDelegatedRequest(
      Logger,
      Request.Method,
      Request.Path.Value,
      agentDelegation.ActorPrincipalId.Value,
      agentDelegation.SubjectPrincipalId.Value,
      agentDelegation.DelegationId.Value);
  }

  [LoggerMessage(EventId = 4090001, Level = LogLevel.Information, Message = "Delegated request {Method} {Path} by agent {ActorPrincipalId} for {SubjectPrincipalId} under delegation {DelegationId}")]
  private static partial void LogDelegatedRequest(ILogger logger, string method, string? path, Guid actorPrincipalId, Guid subjectPrincipalId, Guid delegationId);

  private bool TryValidateDpop(string accessToken, string confirmationThumbprint)
  {
    Microsoft.Extensions.Primitives.StringValues dpopStringValues = Request.Headers[DPoPProof.HeaderName];
    if (dpopStringValues.Count > 1)
    {
      return false;
    }

    Uri? publicOriginUri = PublicRequestOrigin.Resolve(Request);
    if (publicOriginUri is null)
    {
      return false;
    }

    var requestUri = new Uri(publicOriginUri.AbsoluteUri.TrimEnd('/') + Request.Path.ToUriComponent(), UriKind.Absolute);
    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      dpopStringValues.Count == 1 ? dpopStringValues.ToString() : null,
      Request.Method,
      DPoPProof.Htu(requestUri),
      accessToken,
      confirmationThumbprint,
      DpopReplayStore);
    return dPoPValidationResult.IsValid;
  }

  private static bool IsAgentTokenScheme(string scheme) =>
    string.Equals(scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
    || string.Equals(scheme, DPoPProof.AuthorizationScheme, StringComparison.OrdinalIgnoreCase);
}
