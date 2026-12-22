#region Purpose
// Server-side handler for the GetCredentials query: lists the CALLER's own credentials, never
// another principal's.
#endregion

#region Design
// IDOR rule (task 104-005, load-bearing): the principal id comes ONLY from
// ICurrentPrincipalAccessor; the query does not name a caller (task 458-008). There is
// no "list someone else's credentials" code path to accidentally reach; the query implicitly scopes
// to the caller by construction, not by a runtime ownership check (contrast RevokeCredential.Handler,
// where an ownership check IS needed because the target is chosen by CredentialId, not implied by the
// caller).
// Null caller -> 401 is defense-in-depth: [EndpointAuthorize(Policy=CredentialManageSelf)]
// already requires an authenticated principal to reach this handler at all (same posture as
// IAgentCallerContext's Design region).
// Secret-material omission (load-bearing, security): CredentialSummary's constructor only ever
// receives Id/Type/Label/Nickname/CreatedAt/RevokedAt/IsActive/RegisteredWith/Fingerprint/
// LastUsedAt/AccountHint (the display-only Entra account text, task 250 — caller-scoped PII) —
// Credential.Handle and Credential.PublicMaterial are never read here, so there is no code path that
// could accidentally leak them even under a future refactor that adds a field; the contract's
// CredentialSummary shape (see get-credentials.cs's Design region) is what makes serializing either
// one impossible even if this handler tried. Fingerprint (task 248-001) is Credential.Fingerprint —
// the domain computes the one-way digest from its private handle field; this handler never touches
// the handle bytes to produce it.
// A pure read — no IPrincipalStore Update* call, so no concurrency note applies (matches
// GetCurrentSession.Handler's Design region reasoning).
// Availability flags (task 282): CanRevoke / CanRename per row and CanLinkMicrosoft365 for the page
// come from CredentialRules over the caller's ACTIVE credentials — the count RevokeCredential.Handler
// checks and the types EntraAccountLinker checks — plus EntraSignInOffer (the same answer
// GetSignInMethods gives the login page). With IncludeRevoked=true the revoked rows are listed
// but never counted, and get both flags false.
// CanAddPasskey (task 561) is PasskeyAudiencePolicy.AllowsAddPasskeyAsync for the caller, the same
// answer the add-passkey endpoints enforce.
// Search (task 345) narrows the returned rows to those whose DisplayName, label, nickname, account
// hint or fingerprint contains the term, ignoring case. It runs after the flags, so availability
// is still computed over every active credential.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.GetCredentials;

public sealed partial class GetCredentials
{
  public class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IPrincipalStore PrincipalStore;
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IOptions<EntraAuthenticationOptions> EntraAuthenticationOptions;
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly IPermissionEvaluator PermissionEvaluator;

    public Handler
    (
      IPrincipalStore principalStore,
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IOptions<EntraAuthenticationOptions> entraAuthenticationOptions,
      ISiteSettingsStore siteSettingsStore,
      IPermissionEvaluator permissionEvaluator
    )
    {
      PermissionEvaluator = permissionEvaluator;
      PrincipalStore = principalStore;
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      EntraAuthenticationOptions = entraAuthenticationOptions;
      SiteSettingsStore = siteSettingsStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Query query, CancellationToken cancellationToken)
    {
      PrincipalId? callerPrincipalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken);
      if (callerPrincipalId is null)
      {
        return IdentityProblems.Unauthenticated();
      }

      IReadOnlyList<Credential> credentials =
        await PrincipalStore.ListCredentialsAsync(callerPrincipalId.Value, query.IncludeRevoked, cancellationToken);

      Credential[] active = [.. credentials.Where(static credential => !credential.IsRevoked)];
      bool canRevoke = CredentialRules.CanRevoke(active.Length);

      var summaries = credentials
        .Select(credential => new CredentialSummary(
          credential.Id,
          credential.CredentialType,
          credential.Label,
          credential.Nickname,
          credential.CreatedAt,
          credential.RevokedAt,
          isActive: !credential.IsRevoked,
          credential.RegisteredWith,
          credential.Fingerprint,
          credential.LastUsedAt,
          credential.AccountHint,
          canRevoke: canRevoke && !credential.IsRevoked,
          canRename: !credential.IsRevoked))
        .Where(credentialSummary => CredentialSummary.Matches(credentialSummary, query.Search))
        .ToList();

      bool microsoft365Offered = await EntraSignInOffer.IsOfferedAsync(EntraAuthenticationOptions.Value, SiteSettingsStore, cancellationToken);
      bool canLinkMicrosoft365 =
        CredentialRules.CanLinkMicrosoft365(microsoft365Offered, active.Select(static credential => credential.CredentialType));
      bool canAddPasskey = await PasskeyAudiencePolicy.AllowsAddPasskeyAsync(
        SiteSettingsStore,
        PermissionEvaluator,
        callerPrincipalId.Value,
        cancellationToken);
      return new Response(summaries, canLinkMicrosoft365, canAddPasskey);
    }
  }
}
