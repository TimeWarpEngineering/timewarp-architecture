#region Purpose
// Peek only a merge parked for the current session principal. Refresh leaves the proof usable.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.GetEntraMerge;

public sealed partial class GetEntraMerge
{
  public class Handler(
    IParkedEntraClaimsStore parkedEntraClaimsStore,
    IEntraChoiceTicketAccessor entraChoiceTicketAccessor,
    IBrowserSessionService browserSessionService,
    ISiteSettingsStore siteSettingsStore,
    IOptions<EntraAuthenticationOptions> options) : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Query query, CancellationToken cancellationToken)
    {
      if (!entraChoiceTicketAccessor.TryReadParkId(out string parkId)
          || !parkedEntraClaimsStore.TryGet(parkId, out ParkedEntraClaims? parkedEntraClaims)
          || parkedEntraClaims?.OwnerPrincipalId is null || parkedEntraClaims.CallerPrincipalId is not PrincipalId callerPrincipalId
          || callerPrincipalId != await browserSessionService.GetCurrentPrincipalIdAsync(cancellationToken))
      {
        return new Response(null, null, null, null);
      }

      EntraIdTokenClaims entraIdTokenClaims = parkedEntraClaims.EntraIdTokenClaims;
      string account = entraIdTokenClaims.AccountHint ?? "Microsoft 365 " + CredentialFingerprint.Compute(EntraAccountHandle.Encode(entraIdTokenClaims.TenantId, entraIdTokenClaims.ObjectId));
      SiteSettings? siteSettings = await siteSettingsStore.GetAsync(cancellationToken);
      string organization = EntraOrganization.Label(entraIdTokenClaims.TenantId, siteSettings, options.Value);
      return new Response(parkId, account, organization, PasskeyAccountName.For(callerPrincipalId),
        EntraOrganization.Describe(entraIdTokenClaims.TenantId, siteSettings, options.Value));
    }
  }
}
