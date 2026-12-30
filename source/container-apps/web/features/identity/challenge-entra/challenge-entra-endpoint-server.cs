#region Purpose
// Hand-written FastEndpoint that issues Challenge("entra") for link or bootstrap.
#endregion

#region Design
// Generated [ApiEndpoint] handlers always serialize a mediator JSON body; Challenge writes a 302
// (or the fake handler completes the ticket). AllowAnonymous at the HTTP metadata so bootstrap
// works. Link checks identity-session explicitly and redirects refusals to Settings, which
// requires sign-in. Bootstrap returns 404 for an unwired scheme and 403 when disabled.
// Disabling sign-in also stops tickets in progress and pending merge confirmations.
// Existing credentials and sessions stay.
// The 400 and 403 bodies are SharedProblemDetails (EntraTicketHttp.WriteProblemAsync), so they are
// declared as that type, not ProducesProblem's MVC ProblemDetails, and the document has one
// problem schema (task 458-004).
// prompt=select_account is on OpenIdConnectOptions; the test fake handler ignores it.
// FastEndpoints auto-sends 204 unless Send.* or MarkResponseStart runs — Challenge/Redirect write
// headers without HasStarted on TestServer, so we mark after ChallengeAsync.
// WithTags("Identity") is the tag the generator gives its siblings (namespace leaf), so Scalar
// groups this operation with them.
// OpenAPI (task 458-007): 302 with Location replaces FastEndpoints' default 204, and the mode and
// returnUrl query parameters the handler reads are declared (BrowserNavigationOpenApi's Design
// region). mode's enum is the EntraTicketProcessor constants the handler compares against.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

public sealed class ChallengeEntraEndpoint : EndpointWithoutRequest
{
  public override void Configure()
  {
    Get(ChallengeEntra.Path.TrimStart('/'));
    AllowAnonymous();
    Summary(endpointSummary =>
    {
      endpointSummary.Description =
        "Intentionally anonymous. A visitor with no session can start Microsoft 365 bootstrap. "
        + "Link mode redirects to Settings when the identity session is missing. "
        + "Bootstrap returns 403 when disabled and 404 when unwired. Link returns to Settings in either case. "
        + "mode must be link or bootstrap (400). Success is an OIDC redirect.";
      endpointSummary.Responses[302] = "Redirect to Microsoft or back to Settings for a link refusal.";
      endpointSummary.Responses[400] = "mode must be link or bootstrap.";
      endpointSummary.Responses[403] = "Entra sign-in is disabled.";
      endpointSummary.Responses[404] = "Microsoft 365 is not wired (no client id).";
    });
    Description
    (
      routeHandlerBuilder =>
      {
        routeHandlerBuilder
          .WithTags("Identity")
          .WithMetadata(new OpenApiOperationName(ChallengeEntra.OperationName, ChallengeEntra.OperationDescription))
          .ClearDefaultProduces(StatusCodes.Status204NoContent)
          .Produces(StatusCodes.Status302Found)
          .Produces<SharedProblemDetails>(400, SharedProblemDetailsHttp.MediaType)
          .Produces<SharedProblemDetails>(403, SharedProblemDetailsHttp.MediaType)
          .Produces(404)
          .AddOpenApiOperationTransformer((openApiOperation, openApiOperationTransformerContext, cancellationToken) =>
          {
            _ = openApiOperationTransformerContext;
            _ = cancellationToken;
            BrowserNavigationOpenApi.AddQuery
            (
              openApiOperation,
              "mode",
              "link adds Microsoft 365 to the signed-in principal. bootstrap signs in or creates one.",
              required: true,
              EntraTicketProcessor.ModeLink,
              EntraTicketProcessor.ModeBootstrap
            );
            BrowserNavigationOpenApi.AddQuery
            (
              openApiOperation,
              "returnUrl",
              "Local path to return to after sign-in. A missing or non-local path, or a sign-in page, becomes /.",
              required: false
            );
            BrowserNavigationOpenApi.AddLocation
            (
              openApiOperation,
              "302",
              "The Microsoft identity platform authorize URL or Settings for a link refusal.",
              example: null
            );
            return Task.CompletedTask;
          });
      }
    );
  }

  public override async Task HandleAsync(CancellationToken cancellationToken)
  {
    EntraAuthenticationOptions entraAuthenticationOptions = HttpContext.RequestServices
      .GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    string mode = HttpContext.Request.Query["mode"].ToString();
    bool isLink = string.Equals(mode, EntraTicketProcessor.ModeLink, StringComparison.OrdinalIgnoreCase);
    if (isLink && !entraAuthenticationOptions.IsWired)
    {
      EntraTicketHttp.RedirectLinkFailure(HttpContext, IdentityProblems.SignInDisabled());
      return;
    }

    if (!entraAuthenticationOptions.IsWired)
    {
      await Send.NotFoundAsync(cancellation: cancellationToken);
      return;
    }

    IEntraSignInPolicy entraSignInPolicy = HttpContext.RequestServices.GetRequiredService<IEntraSignInPolicy>();
    EntraSignInDecision entraSignInDecision = await entraSignInPolicy.EvaluateAsync(
      EntraSignInMode.Challenge,
      tenantId: null,
      cancellationToken);
    if (!entraSignInDecision.Allowed)
    {
      if (isLink)
      {
        EntraTicketHttp.RedirectLinkFailure(HttpContext, entraSignInDecision.SharedProblemDetails ?? IdentityProblems.SignInDisabled());
        return;
      }

      await EntraTicketHttp.WriteProblemAsync(
        HttpContext,
        entraSignInDecision.SharedProblemDetails ?? IdentityProblems.SignInDisabled(),
        cancellationToken);
      return;
    }

    bool isBootstrap = string.Equals(mode, EntraTicketProcessor.ModeBootstrap, StringComparison.OrdinalIgnoreCase);
    if (!isLink && !isBootstrap)
    {
      await EntraTicketHttp.WriteProblemAsync(HttpContext, IdentityProblems.InvalidEntraMode(), cancellationToken);
      return;
    }

    string returnUrl = LocalReturnUrl.Sanitize(HttpContext.Request.Query["returnUrl"].ToString());
    AuthenticationProperties authenticationProperties = new()
    {
      RedirectUri = returnUrl
    };
    authenticationProperties.Items[EntraLinkDefaults.ReturnUrlItemKey] = returnUrl;
    authenticationProperties.Items[EntraLinkDefaults.ModeItemKey] = isLink
      ? EntraTicketProcessor.ModeLink
      : EntraTicketProcessor.ModeBootstrap;

    if (isLink)
    {
      if (await HttpContext.RequestServices.GetRequiredService<IBrowserSessionService>().GetCurrentPrincipalIdAsync(cancellationToken) is not PrincipalId callerPrincipalId)
      {
        EntraTicketHttp.RedirectLinkFailure(HttpContext, IdentityProblems.Unauthenticated());
        return;
      }

      authenticationProperties.Items[EntraLinkDefaults.LinkCallerPrincipalIdItemKey] = callerPrincipalId.Value.ToString();
    }

    await HttpContext.ChallengeAsync(entraSignInDecision.UseOrganizations ? EntraAuthenticationRegistration.WorkScheme : EntraLinkDefaults.Scheme, authenticationProperties);
    HttpContext.MarkResponseStart();
  }
}
