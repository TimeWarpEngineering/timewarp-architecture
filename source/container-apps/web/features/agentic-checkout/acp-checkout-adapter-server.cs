#region Purpose
// Agentic Commerce Protocol (ACP) adapter: the /.well-known/acp.json discovery document and the ACP checkout routes over the shared checkout primitive.
#endregion

#region Design
// Spec: https://agenticcommerce.dev/docs/reference/checkout (API-Version 2026-01-30). Routes under
// ApiBasePath (/acp/v1): POST /checkout_sessions, GET /checkout_sessions/{id}, POST
// /checkout_sessions/{id} (update), POST /checkout_sessions/{id}/complete, POST
// /checkout_sessions/{id}/cancel. Each sends the neutral mediator command, so validation, the
// lifecycle, and x402 payment are the primitive's; this file translates bodies and statuses only.
// Discovery: ACP has no published discovery spec yet, so acp.json carries what the isitagentready
// ACP check reads: protocol {name "acp", version}, an absolute api_base_url on the request origin,
// non-empty transports, and non-empty capabilities.services, plus the route list and the payment
// handler. Answers GET and HEAD, anonymous, never 402, Access-Control-Allow-Origin: *.
// Statuses: ReadyForPayment → ready_for_payment, CompleteInProgress → complete_in_progress,
// Completed → completed, Canceled → canceled. Currency is lowercase ISO 4217 and amounts are minor
// units, as in ACP. Requests: items [{id, quantity}] (or line_items, either shape); complete takes
// payment_data.token (or payment_data.instrument.credential.token), else PAYMENT-SIGNATURE.
// Errors are ACP's {type, code, message} with the primitive's status, except cancel of a session
// that is not open, which ACP answers 405. API-Version is echoed on every adapter response; it is
// not required on the request. A 402 also carries PAYMENT-REQUIRED.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

internal static class AcpCheckoutAdapter
{
  public const string DiscoveryPath = AgentDiscoveryLinks.AcpDiscoveryPath;
  public const string ApiBasePath = AgentDiscoveryLinks.AcpApiBasePath;
  public const string SessionsPath = ApiBasePath + "/checkout_sessions";
  public const string SessionPath = SessionsPath + "/{id}";
  public const string CompletePath = SessionPath + "/complete";
  public const string CancelPath = SessionPath + "/cancel";
  public const string Version = "2026-01-30";
  public const string ApiVersionHeaderName = "API-Version";
  public const string SpecUrl = "https://agenticcommerce.dev/docs/reference/checkout";

  private static readonly string[] GetAndHead = [HttpMethods.Get, HttpMethods.Head];

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    endpointRouteBuilder.MapMethods
    (
      DiscoveryPath,
      GetAndHead,
      (HttpContext httpContext, IOptions<CheckoutOptions> checkoutOptions) =>
        AgenticCheckoutHttp.ServeDiscovery(httpContext, originUri => RenderDiscovery(originUri, checkoutOptions.Value))
    ).AllowAnonymous();

    endpointRouteBuilder.MapPost(SessionsPath, CreateAsync).AllowAnonymous();
    endpointRouteBuilder.MapGet(SessionPath, GetAsync).AllowAnonymous();
    endpointRouteBuilder.MapPost(SessionPath, UpdateAsync).AllowAnonymous();
    endpointRouteBuilder.MapPost(CompletePath, CompleteAsync).AllowAnonymous();
    endpointRouteBuilder.MapPost(CancelPath, CancelAsync).AllowAnonymous();
  }

  public static JsonObject RenderDiscovery(Uri originUri, CheckoutOptions checkoutOptions)
  {
    ArgumentNullException.ThrowIfNull(originUri);
    ArgumentNullException.ThrowIfNull(checkoutOptions);
    string sessionsUrl = AgenticCheckoutHttp.Absolute(originUri, SessionsPath);
    return new JsonObject
    {
      ["protocol"] = new JsonObject
      {
        ["name"] = "acp",
        ["version"] = Version,
      },
      ["api_base_url"] = AgenticCheckoutHttp.Absolute(originUri, ApiBasePath),
      ["transports"] = AgenticCheckoutHttp.Strings("rest"),
      ["capabilities"] = new JsonObject
      {
        ["services"] = AgenticCheckoutHttp.Strings("checkout"),
        ["payment_handlers"] = AgenticCheckoutHttp.Strings("x402"),
      },
      ["endpoints"] = new JsonObject
      {
        ["create_checkout_session"] = "POST " + sessionsUrl,
        ["get_checkout_session"] = "GET " + sessionsUrl + "/{checkout_session_id}",
        ["update_checkout_session"] = "POST " + sessionsUrl + "/{checkout_session_id}",
        ["complete_checkout_session"] = "POST " + sessionsUrl + "/{checkout_session_id}/complete",
        ["cancel_checkout_session"] = "POST " + sessionsUrl + "/{checkout_session_id}/cancel",
      },
      ["payment"] = new JsonObject
      {
        ["provider"] = "x402",
        ["network"] = checkoutOptions.Network,
        ["enabled"] = checkoutOptions.Enabled,
      },
      ["documentation"] = SpecUrl,
    };
  }

  private static async Task<IResult> CreateAsync(HttpContext httpContext, ISender sender, CancellationToken cancellationToken)
  {
    (JsonObject? bodyJsonObject, bool malformed) = await AgenticCheckoutHttp.ReadBodyAsync(httpContext.Request, cancellationToken).ConfigureAwait(false);
    if (malformed)
    {
      return Error(httpContext, StatusCodes.Status400BadRequest, "invalid_request", "The body must be a JSON object with items.");
    }

    CreateCheckoutSession.Command command = new() { Items = ReadItems(bodyJsonObject) };
    OneOf<CreateCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender.Send(command, cancellationToken).ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView, StatusCodes.Status201Created), sharedProblemDetails => Problem(httpContext, sharedProblemDetails));
  }

  private static async Task<IResult> GetAsync(HttpContext httpContext, string id, ISender sender, CancellationToken cancellationToken)
  {
    if (!CheckoutSessionId.TryParse(id, CultureInfo.InvariantCulture, out CheckoutSessionId checkoutSessionId))
    {
      return NotFound(httpContext);
    }

    OneOf<GetCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender
      .Send(new GetCheckoutSession.Query { CheckoutSessionId = checkoutSessionId }, cancellationToken)
      .ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView), sharedProblemDetails => Problem(httpContext, sharedProblemDetails));
  }

  private static async Task<IResult> UpdateAsync(HttpContext httpContext, string id, ISender sender, CancellationToken cancellationToken)
  {
    if (!CheckoutSessionId.TryParse(id, CultureInfo.InvariantCulture, out CheckoutSessionId checkoutSessionId))
    {
      return NotFound(httpContext);
    }

    (JsonObject? bodyJsonObject, bool malformed) = await AgenticCheckoutHttp.ReadBodyAsync(httpContext.Request, cancellationToken).ConfigureAwait(false);
    if (malformed)
    {
      return Error(httpContext, StatusCodes.Status400BadRequest, "invalid_request", "The body must be a JSON object with items.");
    }

    UpdateCheckoutSession.Command command = new() { CheckoutSessionId = checkoutSessionId, Items = ReadItems(bodyJsonObject) };
    OneOf<UpdateCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender.Send(command, cancellationToken).ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView), sharedProblemDetails => Problem(httpContext, sharedProblemDetails));
  }

  private static async Task<IResult> CompleteAsync(HttpContext httpContext, string id, ISender sender, CancellationToken cancellationToken)
  {
    if (!CheckoutSessionId.TryParse(id, CultureInfo.InvariantCulture, out CheckoutSessionId checkoutSessionId))
    {
      return NotFound(httpContext);
    }

    (JsonObject? bodyJsonObject, bool malformed) = await AgenticCheckoutHttp.ReadBodyAsync(httpContext.Request, cancellationToken).ConfigureAwait(false);
    if (malformed)
    {
      return Error(httpContext, StatusCodes.Status400BadRequest, "invalid_request", "The body must be a JSON object.");
    }

    var paymentDataJsonObject = bodyJsonObject?["payment_data"] as JsonObject;
    var credentialJsonObject = (paymentDataJsonObject?["instrument"] as JsonObject)?["credential"] as JsonObject;
    string? token = AgenticCheckoutHttp.ReadString(paymentDataJsonObject?["token"])
      ?? AgenticCheckoutHttp.ReadString(credentialJsonObject?["token"]);
    CompleteCheckoutSession.Command command = new() { CheckoutSessionId = checkoutSessionId, PaymentToken = token };
    OneOf<CompleteCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender.Send(command, cancellationToken).ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView), sharedProblemDetails => Problem(httpContext, sharedProblemDetails));
  }

  private static async Task<IResult> CancelAsync(HttpContext httpContext, string id, ISender sender, CancellationToken cancellationToken)
  {
    if (!CheckoutSessionId.TryParse(id, CultureInfo.InvariantCulture, out CheckoutSessionId checkoutSessionId))
    {
      return NotFound(httpContext);
    }

    OneOf<CancelCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender
      .Send(new CancelCheckoutSession.Command { CheckoutSessionId = checkoutSessionId }, cancellationToken)
      .ConfigureAwait(false);
    return resultOneOf.Match
    (
      response => Session(httpContext, response.CheckoutSessionView),
      sharedProblemDetails => sharedProblemDetails.Status == StatusCodes.Status409Conflict
        ? Error(httpContext, StatusCodes.Status405MethodNotAllowed, CheckoutService.ErrorNotOpen, sharedProblemDetails.Detail ?? "The session cannot be canceled.")
        : Problem(httpContext, sharedProblemDetails)
    );
  }

  private static List<CheckoutItem> ReadItems(JsonObject? bodyJsonObject) =>
    AgenticCheckoutHttp.ReadItems((bodyJsonObject?["items"] ?? bodyJsonObject?["line_items"]) as JsonArray);

  public static string Status(CheckoutSessionStatus checkoutSessionStatus) =>
    checkoutSessionStatus switch
    {
      CheckoutSessionStatus.ReadyForPayment => "ready_for_payment",
      CheckoutSessionStatus.CompleteInProgress => "complete_in_progress",
      CheckoutSessionStatus.Completed => "completed",
      CheckoutSessionStatus.Canceled => "canceled",
      _ => "not_ready_for_payment",
    };

  private static IResult Session(HttpContext httpContext, CheckoutSessionView checkoutSessionView, int statusCode = StatusCodes.Status200OK)
  {
    Uri? originUri = AgenticCheckoutHttp.ResolveOrigin(httpContext);
    if (originUri is null)
    {
      return AgenticCheckoutHttp.NoOrigin();
    }

    string sessionUrl = AgenticCheckoutHttp.Absolute(originUri, SessionsPath) + "/" + checkoutSessionView.CheckoutSessionId;
    JsonArray lineItemsJsonArray = [];
    for (int index = 0; index < checkoutSessionView.LineItems.Count; index++)
    {
      CheckoutLineItemView checkoutLineItemView = checkoutSessionView.LineItems[index];
      lineItemsJsonArray.Add
      (
        new JsonObject
        {
          ["id"] = "li_" + (index + 1).ToString(CultureInfo.InvariantCulture),
          ["item"] = new JsonObject
          {
            ["id"] = checkoutLineItemView.OfferId,
            ["quantity"] = checkoutLineItemView.Quantity,
          },
          ["title"] = checkoutLineItemView.Title,
          ["base_amount"] = checkoutLineItemView.AmountMinor,
          ["discount"] = 0,
          ["subtotal"] = checkoutLineItemView.AmountMinor,
          ["tax"] = 0,
          ["total"] = checkoutLineItemView.AmountMinor,
        }
      );
    }

    long totalMinor = checkoutSessionView.TotalMinor;
    JsonObject sessionJsonObject = new()
    {
      ["id"] = checkoutSessionView.CheckoutSessionId.ToString(),
      ["status"] = Status(checkoutSessionView.CheckoutSessionStatus),
      ["currency"] = checkoutSessionView.Currency.ToLowerInvariant(),
      ["capabilities"] = new JsonObject
      {
        ["payment_handlers"] = AgenticCheckoutHttp.Strings("x402"),
      },
      ["payment_provider"] = new JsonObject
      {
        ["provider"] = "x402",
        ["supported_payment_methods"] = AgenticCheckoutHttp.Strings("x402"),
      },
      ["line_items"] = lineItemsJsonArray,
      ["fulfillment_options"] = new JsonArray(),
      ["totals"] = new JsonArray
      (
        Total("items_base_amount", "Item(s) total", totalMinor),
        Total("subtotal", "Subtotal", totalMinor),
        Total("tax", "Tax", 0),
        Total("total", "Total", totalMinor)
      ),
      ["messages"] = new JsonArray(),
      ["links"] = new JsonArray
      (
        new JsonObject { ["type"] = "self", ["url"] = sessionUrl }
      ),
      ["expires_at"] = checkoutSessionView.ExpiresAt.ToString("O", CultureInfo.InvariantCulture),
    };

    if (checkoutSessionView.CheckoutSessionStatus is CheckoutSessionStatus.Completed)
    {
      sessionJsonObject["order"] = new JsonObject
      {
        ["id"] = checkoutSessionView.CheckoutSessionId.ToString(),
        ["checkout_session_id"] = checkoutSessionView.CheckoutSessionId.ToString(),
        ["permalink_url"] = sessionUrl,
        ["payment_transaction"] = checkoutSessionView.PaymentTransaction,
        ["credits_granted"] = checkoutSessionView.CreditsGranted,
      };
    }

    httpContext.Response.Headers[ApiVersionHeaderName] = Version;
    return AgenticCheckoutHttp.Json(sessionJsonObject, statusCode);
  }

  private static JsonObject Total(string type, string displayText, long amountMinor) =>
    new() { ["type"] = type, ["display_text"] = displayText, ["amount"] = amountMinor };

  private static IResult Problem(HttpContext httpContext, SharedProblemDetails sharedProblemDetails) =>
    Error
    (
      httpContext,
      sharedProblemDetails.Status ?? StatusCodes.Status500InternalServerError,
      AgenticCheckoutHttp.ErrorCode(sharedProblemDetails) ?? "invalid_request",
      sharedProblemDetails.Detail ?? sharedProblemDetails.Title ?? "Checkout failed."
    );

  private static IResult NotFound(HttpContext httpContext) =>
    Error(httpContext, StatusCodes.Status404NotFound, CheckoutService.ErrorNotFound, "No checkout session has this id.");

  private static IResult Error(HttpContext httpContext, int statusCode, string code, string message)
  {
    string type = statusCode switch
    {
      StatusCodes.Status402PaymentRequired => "payment_required",
      StatusCodes.Status404NotFound => "not_found",
      >= StatusCodes.Status500InternalServerError => "service_unavailable",
      _ => "invalid_request",
    };
    httpContext.Response.Headers[ApiVersionHeaderName] = Version;
    return AgenticCheckoutHttp.Json
    (
      new JsonObject
      {
        ["type"] = type,
        ["code"] = code,
        ["message"] = message,
      },
      statusCode
    );
  }
}
