#region Purpose
// Complete an explicitly confirmed Microsoft 365 merge in the original local session.
#endregion

#region Design
// The form carries a random, single-use, short-lived proof bound to both principals.
// Only the server holds the claims. Re-evaluate issuer, policy and ownership on submission.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

public sealed class ConfirmEntraMergeEndpoint : EndpointWithoutRequest
{
  internal static readonly string RoutePath = EntraLinkResult.ConfirmPath.TrimStart('/');

  public override void Configure()
  {
    Post(RoutePath);
    AuthSchemes(IdentitySessionDefaults.Scheme);
    Description(routeHandlerBuilder => routeHandlerBuilder.ExcludeFromDescription());
  }

  public override async Task HandleAsync(CancellationToken cancellationToken)
  {
    PrincipalId? callerPrincipalId = await HttpContext.RequestServices.GetRequiredService<IBrowserSessionService>().GetCurrentPrincipalIdAsync(cancellationToken);
    if (callerPrincipalId is null || !HttpContext.Request.HasFormContentType)
    {
      EntraTicketHttp.RedirectLinkFailure(HttpContext, IdentityProblems.Unauthenticated());
      return;
    }

    IFormCollection formCollection = await HttpContext.Request.ReadFormAsync(cancellationToken);
    IParkedEntraClaimsStore parkedEntraClaimsStore = HttpContext.RequestServices.GetRequiredService<IParkedEntraClaimsStore>();
    if (!parkedEntraClaimsStore.TryConsume(formCollection["proof"].ToString(), out ParkedEntraClaims? parkedEntraClaims)
        || parkedEntraClaims?.OwnerPrincipalId is not PrincipalId ownerPrincipalId || parkedEntraClaims.CallerPrincipalId != callerPrincipalId)
    {
      EntraTicketHttp.RedirectLinkFailure(HttpContext, IdentityProblems.EntraMergeExpired());
      return;
    }

    EntraTicketProcessor entraTicketProcessor = HttpContext.RequestServices.GetRequiredService<EntraTicketProcessor>();
    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(parkedEntraClaims.EntraIdTokenClaims, EntraTicketProcessor.ModeLink,
      callerPrincipalId, cancellationToken, ownerPrincipalId);
    if (!result.IsT0)
    {
      EntraTicketHttp.RedirectLinkFailure(HttpContext,
        result.IsT2 ? result.AsT2 : IdentityProblems.EntraOwnerChanged());
      return;
    }

    await entraTicketProcessor.FillDomainAsync(parkedEntraClaims.EntraIdTokenClaims, cancellationToken);
    HttpContext.Response.Redirect(parkedEntraClaims.Destination);
    HttpContext.MarkResponseStart();
  }
}
