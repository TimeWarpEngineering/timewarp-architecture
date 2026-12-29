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
  internal const string RoutePath = "api/identity/entra/confirm-merge";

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
      await Send.UnauthorizedAsync(cancellation: cancellationToken);
      return;
    }

    IFormCollection formCollection = await HttpContext.Request.ReadFormAsync(cancellationToken);
    IParkedEntraClaimsStore parkedEntraClaimsStore = HttpContext.RequestServices.GetRequiredService<IParkedEntraClaimsStore>();
    if (!parkedEntraClaimsStore.TryConsume(formCollection["proof"].ToString(), out ParkedEntraClaims? parkedEntraClaims)
        || parkedEntraClaims?.OwnerPrincipalId is not PrincipalId ownerPrincipalId || parkedEntraClaims.CallerPrincipalId != callerPrincipalId)
    {
      await EntraTicketHttp.WriteProblemAsync(HttpContext, IdentityProblems.EntraChoiceExpired(), cancellationToken);
      return;
    }

    EntraTicketProcessor entraTicketProcessor = HttpContext.RequestServices.GetRequiredService<EntraTicketProcessor>();
    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(parkedEntraClaims.EntraIdTokenClaims, EntraTicketProcessor.ModeLink,
      callerPrincipalId, cancellationToken, ownerPrincipalId);
    if (!result.IsT0)
    {
      await EntraTicketHttp.WriteProblemAsync(HttpContext,
        result.IsT2 ? result.AsT2 : IdentityProblems.AccountNotMergeable(), cancellationToken);
      return;
    }

    HttpContext.Response.Redirect(parkedEntraClaims.Destination);
    HttpContext.MarkResponseStart();
  }
}
