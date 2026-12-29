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
// LastUsedAt/AccountHint/TenantLabel. Only the tenant portion of an Entra handle is used
// for display. Neither the handle nor public material is serialized.
// A pure read — no IPrincipalStore Update* call, so no concurrency note applies (matches
// GetCurrentSession.Handler's Design region reasoning).
// Link follows the sign-in offer. Only active credentials count towards the revoke guard.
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

    private string? TenantLabel(Credential credential, SiteSettings? siteSettings)
    {
      if (credential.CredentialType != CredentialType.EntraAccount
          || !EntraAccountHandle.TryDecode(credential.Handle, out Guid tenantId, out _))
      {
        return null;
      }

      EntraAcceptedTenant? entraAcceptedTenant = siteSettings?.EntraAcceptedTenants.FirstOrDefault(candidateEntraAcceptedTenant => candidateEntraAcceptedTenant.TenantId == tenantId);
      string? name = entraAcceptedTenant?.DisplayName ?? entraAcceptedTenant?.Domain;
      name ??= tenantId == EntraAuthenticationOptions.Value.HomeTenantId ? "Home organization" : "Organization";
      return $"{name} ({tenantId:D})";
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

      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken);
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
          canRename: !credential.IsRevoked,
          tenantLabel: TenantLabel(credential, siteSettings)))
        .Where(credentialSummary => CredentialSummary.Matches(credentialSummary, query.Search))
        .ToList();

      bool canLinkMicrosoft365 = EntraSignInOffer.IsOffered(EntraAuthenticationOptions.Value, siteSettings);
      bool canAddPasskey = await PasskeyAudiencePolicy.AllowsAddPasskeyAsync(
        SiteSettingsStore,
        PermissionEvaluator,
        callerPrincipalId.Value,
        cancellationToken);
      return new Response(summaries, canLinkMicrosoft365, canAddPasskey);
    }
  }
}
