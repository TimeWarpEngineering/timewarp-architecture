#region Purpose
// HTTP adapter for Entra ticket completion: problem-details or identity-session cookie + redirect.
#endregion

#region Design
// Shared by OpenIdConnect OnTicketReceived and the test fake handler so both paths HandleResponse
// (never let OIDC sign in as the ambient user), then IssueAsync(identity-session) and redirect —
// except unknown-handle bootstrap, which parks claims and 302s to /Login/Microsoft365/Choose.
// Problem responses use the contract-seam serializer so SPA/tests see the same camelCase shape.
// MarkResponseStart after Redirect/WriteAsJson so FastEndpoints does not replace the status with 204.
// TryRead / null-principal failures log one Warning (reason, scheme, claim types only, principal
// null, identity authentication type) and name the failing check in the 400 detail — never values
// or the id_token.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

public static class EntraTicketHttp
{
  private static readonly Action<ILogger, string, string, string, bool, string, Exception?> LogTicketClaimReadFailed =
    LoggerMessage.Define<string, string, string, bool, string>
    (
      LogLevel.Warning,
      new EventId(1, nameof(LogTicketClaimReadFailed)),
      "Entra ticket claim read failed. Reason={Reason} Scheme={Scheme} ClaimTypes={ClaimTypes} PrincipalNull={PrincipalNull} AuthenticationType={AuthenticationType}"
    );

  public static async Task HandleTicketAsync
  (
    HttpContext httpContext,
    ClaimsPrincipal? entraClaimsPrincipal,
    AuthenticationProperties? authenticationProperties,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(httpContext);

    EntraTicketProcessor entraTicketProcessor = httpContext.RequestServices.GetRequiredService<EntraTicketProcessor>();
    IBrowserSessionService browserSessionService = httpContext.RequestServices.GetRequiredService<IBrowserSessionService>();

    AuthenticationProperties ticketAuthenticationProperties = authenticationProperties ?? new AuthenticationProperties();
    string mode = ticketAuthenticationProperties.Items.TryGetValue(EntraLinkDefaults.ModeItemKey, out string? storedMode)
      ? storedMode ?? ""
      : EntraTicketProcessor.ModeBootstrap;
    ticketAuthenticationProperties.Items.TryGetValue(EntraLinkDefaults.LinkCallerPrincipalIdItemKey, out string? callerText);
    PrincipalId? callerPrincipalId = Guid.TryParse(callerText, out Guid callerGuid) && callerGuid != Guid.Empty
      ? PrincipalId.From(callerGuid)
      : null;
    string returnUrl = ticketAuthenticationProperties.Items.TryGetValue(EntraLinkDefaults.ReturnUrlItemKey, out string? storedReturn)
      ? LocalReturnUrl.Sanitize(storedReturn)
      : LocalReturnUrl.Sanitize(ticketAuthenticationProperties.RedirectUri);

    if (entraClaimsPrincipal is null)
    {
      LogClaimReadFailure(httpContext, entraClaimsPrincipal, "MissingPrincipal");
      await WriteProblemAsync(httpContext, IdentityProblems.InvalidEntraTokenMissingPrincipal(), cancellationToken);
      return;
    }

    if (!EntraIdTokenClaims.TryRead(entraClaimsPrincipal, out EntraIdTokenClaims entraIdTokenClaims, out EntraIdTokenClaimReadFailure entraIdTokenClaimReadFailure))
    {
      LogClaimReadFailure(httpContext, entraClaimsPrincipal, entraIdTokenClaimReadFailure.ToString());
      await WriteProblemAsync(httpContext, IdentityProblems.InvalidEntraToken(entraIdTokenClaimReadFailure), cancellationToken);
      return;
    }

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      mode,
      callerPrincipalId,
      cancellationToken);
    if (result.IsT2)
    {
      await WriteProblemAsync(httpContext, result.AsT2, cancellationToken);
      return;
    }

    if (result.IsT1)
    {
      IParkedEntraClaimsStore parkedEntraClaimsStore = httpContext.RequestServices.GetRequiredService<IParkedEntraClaimsStore>();
      string parkId = parkedEntraClaimsStore.Park(new ParkedEntraClaims(entraIdTokenClaims, returnUrl));
      httpContext.Response.Cookies.Append(
        EntraChoiceCookie.CookieName,
        parkId,
        new CookieOptions
        {
          HttpOnly = true,
          Secure = true,
          SameSite = SameSiteMode.Lax,
          IsEssential = true,
          MaxAge = EntraChoiceCookie.Lifetime,
          Path = "/"
        });
      string chooseUrl = EntraChoiceCookie.ChoosePath;
      if (!string.IsNullOrEmpty(returnUrl) && returnUrl != "/")
      {
        chooseUrl += $"?returnUrl={Uri.EscapeDataString(returnUrl)}";
      }

      httpContext.Response.Redirect(chooseUrl);
      httpContext.MarkResponseStart();
      return;
    }

    await browserSessionService.IssueAsync(result.AsT0, entraIdTokenClaims.DisplayName, cancellationToken);
    httpContext.Response.Redirect(returnUrl);
    httpContext.MarkResponseStart();
  }

  public static async Task WriteProblemAsync
  (
    HttpContext httpContext,
    SharedProblemDetails sharedProblemDetails,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(httpContext);
    ArgumentNullException.ThrowIfNull(sharedProblemDetails);

    await SharedProblemDetailsHttp.WriteAsync
    (
      httpContext.Response,
      sharedProblemDetails,
      ContractSerializationDefaults.JsonSerializerOptions,
      cancellationToken
    );
    httpContext.MarkResponseStart();
  }

  private static void LogClaimReadFailure
  (
    HttpContext httpContext,
    ClaimsPrincipal? entraClaimsPrincipal,
    string reason
  )
  {
    ILogger logger = httpContext.RequestServices
      .GetRequiredService<ILoggerFactory>()
      .CreateLogger(typeof(EntraTicketHttp).FullName!);
    string claimTypes = entraClaimsPrincipal is null
      ? ""
      : string.Join(
        ',',
        entraClaimsPrincipal.Claims
          .Select(claim => claim.Type)
          .Distinct(StringComparer.Ordinal)
          .OrderBy(type => type, StringComparer.Ordinal));
    string authenticationType = entraClaimsPrincipal?.Identity?.AuthenticationType ?? "";
    LogTicketClaimReadFailed(
      logger,
      reason,
      EntraLinkDefaults.Scheme,
      claimTypes,
      entraClaimsPrincipal is null,
      authenticationType,
      null);
  }
}
