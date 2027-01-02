#region Purpose
// Bearer-token AuthenticationHandler for the agent-token scheme on api-server: validates the
// Authorization header against IAgentTokenStore and populates HttpContext.User with claims.
#endregion

#region Design
// Behavior is intentional parity with web's AgentTokenAuthenticationHandler
// (web/features/identity/agent-token-authentication-scheme-server.cs) — see that file's Design
// region for full rationale (NoResult vs Fail, quarantine as silent 401, RFC 6750 WWW-Authenticate
// shapes, problem+json bodies via ContractSerializationDefaults).
// Callers of IAgentTokenStore.Validate MUST re-read the principal for liveness (IAgentTokenStore
// Design region) — this handler does that after a successful Validate, same as web.
// Instance TokenWasPresented is safe: ASP.NET Core resolves a fresh handler per request.
// Last-used: same coalesced CredentialUsageRecorder.RecordCoalescedAsync call as web
// after liveness — on this host's own IPrincipalStore. With per-process in-memory stores the key
// row usually lives on web-server, so the Get returns null and the call is a no-op; behind a
// shared durable store it stamps exactly like web.
// Namespace is TimeWarp.Architecture.Api.Server (platform cluster, not Features.Identity).
// Internal: Program registers the scheme against this handler. No other assembly names the class.
// HandleAuthenticateAsync: Quarantine at validation time is a silent Fail -> 401
// HandleAuthenticateAsync: Coalesced last-used stamp for the issuing agent key.
// Credential liveness (task 603): a token whose issuing credential this host's store holds as
// revoked Fails -> 401, like web. Unlike web, a credential the store does not hold passes: with
// per-process in-memory stores the key row usually lives on web-server (see last-used above), so
// failing closed here would reject every token. Behind a shared durable store it matches web.
// HandleAuthenticateAsync: Bound tokens require a DPoP proof after Validate and the credential
// check; DpopFailed selects the DPoP WWW-Authenticate challenge. The Bearer and DPoP schemes are
// both accepted, and the expected htu comes from PublicRequestOrigin (the ingress forwards the
// public origin), as on web. A revoked credential this host holds does not consume a DPoP jti.
// Delegated tokens (task 409) Fail -> 401 here: the agent-human link and its grant live on
// web-server, so this host cannot check that a delegation is still live on each request.
#endregion

namespace TimeWarp.Architecture.Api.Server;

internal sealed class AgentTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
  private readonly IAgentTokenStore AgentTokenStore;
  private readonly IPrincipalStore PrincipalStore;
  private readonly CredentialUsageRecorder CredentialUsageRecorder;
  private readonly IDpopReplayStore DpopReplayStore;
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
    IDpopReplayStore dpopReplayStore
  ) : base(optionsMonitor, loggerFactory, urlEncoder)
  {
    AgentTokenStore = agentTokenStore;
    PrincipalStore = principalStore;
    CredentialUsageRecorder = credentialUsageRecorder;
    DpopReplayStore = dpopReplayStore;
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
    if (credential?.IsRevoked == true)
    {
      return AuthenticateResult.Fail("Issuing credential revoked.");
    }

    if (agentTokenGrant.AgentTokenDelegation is not null)
    {
      return AuthenticateResult.Fail("Delegated tokens are not accepted on this host.");
    }

    if (!TryValidateDpop(token, agentTokenGrant.ConfirmationThumbprint))
    {
      DpopFailed = true;
      return AuthenticateResult.Fail("Invalid DPoP proof.");
    }

    await CredentialUsageRecorder.RecordCoalescedAsync(PrincipalStore, agentTokenGrant.CredentialId, Context.RequestAborted);

    List<Claim> claims = [new Claim(AgentTokenDefaults.PrincipalIdClaimType, agentTokenGrant.PrincipalId.Value.ToString())];
    claims.AddRange(agentTokenGrant.Scopes.Select(scope => new Claim(AgentTokenDefaults.ScopeClaimType, scope)));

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
