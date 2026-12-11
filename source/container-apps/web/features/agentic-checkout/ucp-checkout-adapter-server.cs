#region Purpose
// Universal Commerce Protocol (UCP) adapter: the /.well-known/ucp profile and the UCP REST checkout routes over the shared checkout primitive.
#endregion

#region Design
// Spec: https://ucp.dev/specification/overview/ and the REST binding
// https://ucp.dev/specification/shopping/checkout/rest/ (version 2026-08-25). Routes under
// RestBasePath (/ucp/v1): POST /checkout-sessions, GET and PUT /checkout-sessions/{id},
// POST /checkout-sessions/{id}/complete, POST /checkout-sessions/{id}/cancel. Each one sends the
// neutral mediator command (CreateCheckoutSession, ...), so validation, the lifecycle, and x402
// payment are the primitive's; this file only translates bodies and statuses.
// Profile: the spec's "ucp" envelope (version, services keyed dev.ucp.shopping with a rest
// transport entry, capabilities keyed dev.ucp.shopping.checkout, payment_handlers) plus the
// top-level protocol_version, services, capabilities, and endpoints the isitagentready UCP check
// reads. Every URL is absolute on the request origin (LinkPreview.ResolveOrigin), so no deployment
// host is baked in. spec URLs are the ucp.dev pages (both answered 200 on 2026-12-11).
// Schema URLs: UCP authority binding ties a dev.ucp.* entity's schema to the ucp.dev origin, so a
// platform rejects a dev.ucp.* entity whose schema lives on this host. The shopping service names
// the ucp.dev REST OpenAPI (ShoppingRestSchemaUrl) and the checkout capability names the ucp.dev
// checkout schema (CheckoutSchemaUrl); both answered 200 on 2026-12-11. SchemaPath still serves
// this host's narrower session schema as a plain document; no dev.ucp.* entity points at it.
// The x402 payment handler is listed with its network and whether payment is enabled: a disabled
// rail still shows the handler, and complete answers 503. Its version is the UCP Version date,
// because payment_handler.json response_schema requires YYYY-MM-DD; the x402 generation (2) is
// config.x402_version. Every checkout session response carries
// the same payment_handlers in its ucp envelope, because the official response_checkout_schema
// requires it; the error envelope (status error) does not.
// Statuses: ReadyForPayment → ready_for_complete, CompleteInProgress → complete_in_progress,
// Completed → completed, Canceled → canceled. Amounts are minor units. Requests: line_items
// [{item:{id}, quantity}] (or [{id, quantity}]); complete takes payment_data.credential.token
// (or payment_data.token), else the PAYMENT-SIGNATURE header. Errors keep the primitive's HTTP
// status and carry a UCP messages[] entry (type error, code = the primitive's error code). A 402
// also carries PAYMENT-REQUIRED. The UCP-Agent header is accepted but not required.
// The profile and the schema answer GET and HEAD, anonymous, never 402, with
// Access-Control-Allow-Origin: *.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

internal static class UcpCheckoutAdapter
{
  public const string ProfilePath = AgentDiscoveryLinks.UcpProfilePath;
  public const string RestBasePath = AgentDiscoveryLinks.UcpRestBasePath;
  public const string SessionsPath = RestBasePath + "/checkout-sessions";
  public const string SessionPath = SessionsPath + "/{id}";
  public const string CompletePath = SessionPath + "/complete";
  public const string CancelPath = SessionPath + "/cancel";
  public const string SchemaPath = RestBasePath + "/schemas/checkout-session.json";
  public const string SchemaMediaType = "application/schema+json";
  public const string Version = "2026-08-25";
  public const string ShoppingService = "dev.ucp.shopping";
  public const string CheckoutCapability = "dev.ucp.shopping.checkout";
  public const string PaymentHandlerName = "dev.timewarp.x402";
  public const string OverviewSpecUrl = "https://ucp.dev/specification/overview/";
  public const string CheckoutSpecUrl = "https://ucp.dev/specification/shopping/checkout/rest/";
  public const string X402SpecUrl = "https://www.x402.org/";
  public const string ShoppingRestSchemaUrl = "https://ucp.dev/" + Version + "/services/shopping/rest.openapi.json";
  public const string CheckoutSchemaUrl = "https://ucp.dev/" + Version + "/schemas/shopping/checkout.json";

  private static readonly string[] GetAndHead = [HttpMethods.Get, HttpMethods.Head];

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    endpointRouteBuilder.MapMethods
    (
      ProfilePath,
      GetAndHead,
      (HttpContext httpContext, IOptions<CheckoutOptions> checkoutOptions) =>
        AgenticCheckoutHttp.ServeDiscovery(httpContext, originUri => RenderProfile(originUri, checkoutOptions.Value))
    ).AllowAnonymous();

    endpointRouteBuilder.MapMethods(SchemaPath, GetAndHead, ServeSchema).AllowAnonymous();
    endpointRouteBuilder.MapPost(SessionsPath, CreateAsync).AllowAnonymous();
    endpointRouteBuilder.MapGet(SessionPath, GetAsync).AllowAnonymous();
    endpointRouteBuilder.MapPut(SessionPath, UpdateAsync).AllowAnonymous();
    endpointRouteBuilder.MapPost(CompletePath, CompleteAsync).AllowAnonymous();
    endpointRouteBuilder.MapPost(CancelPath, CancelAsync).AllowAnonymous();
  }

  public static JsonObject RenderProfile(Uri originUri, CheckoutOptions checkoutOptions)
  {
    ArgumentNullException.ThrowIfNull(originUri);
    ArgumentNullException.ThrowIfNull(checkoutOptions);
    string restEndpoint = AgenticCheckoutHttp.Absolute(originUri, RestBasePath);

    JsonObject Services() => new()
    {
      [ShoppingService] = new JsonArray
      (
        new JsonObject
        {
          ["version"] = Version,
          ["spec"] = OverviewSpecUrl,
          ["transport"] = "rest",
          ["schema"] = ShoppingRestSchemaUrl,
          ["endpoint"] = restEndpoint,
        }
      ),
    };

    JsonObject Capabilities() => new()
    {
      [CheckoutCapability] = new JsonArray
      (
        new JsonObject
        {
          ["version"] = Version,
          ["spec"] = CheckoutSpecUrl,
          ["schema"] = CheckoutSchemaUrl,
        }
      ),
    };

    return new JsonObject
    {
      ["protocol_version"] = Version,
      ["ucp"] = new JsonObject
      {
        ["version"] = Version,
        ["services"] = Services(),
        ["capabilities"] = Capabilities(),
        ["payment_handlers"] = PaymentHandlers(checkoutOptions),
      },
      ["services"] = Services(),
      ["capabilities"] = Capabilities(),
      ["endpoints"] = new JsonObject
      {
        ["rest"] = restEndpoint,
        ["create_checkout"] = AgenticCheckoutHttp.Absolute(originUri, SessionsPath),
        ["get_checkout"] = AgenticCheckoutHttp.Absolute(originUri, SessionsPath) + "/{id}",
        ["update_checkout"] = AgenticCheckoutHttp.Absolute(originUri, SessionsPath) + "/{id}",
        ["complete_checkout"] = AgenticCheckoutHttp.Absolute(originUri, SessionsPath) + "/{id}/complete",
        ["cancel_checkout"] = AgenticCheckoutHttp.Absolute(originUri, SessionsPath) + "/{id}/cancel",
      },
    };
  }

  public static JsonObject PaymentHandlers(CheckoutOptions checkoutOptions) =>
    new()
    {
      [PaymentHandlerName] = new JsonArray
      (
        new JsonObject
        {
          ["id"] = "x402",
          ["version"] = Version,
          ["spec"] = X402SpecUrl,
          ["config"] = new JsonObject
          {
            ["x402_version"] = 2,
            ["scheme"] = "exact",
            ["network"] = checkoutOptions.Network,
            ["enabled"] = checkoutOptions.Enabled,
            ["credential"] = "payment_data.credential.token carries the base64 x402 v2 payment payload; PAYMENT-SIGNATURE works too.",
          },
        }
      ),
    };

  private static IResult ServeSchema(HttpContext httpContext)
  {
    httpContext.Response.Headers.AccessControlAllowOrigin = "*";
    return Results.Text(UcpCheckoutSchema.Json, SchemaMediaType);
  }

  private static async Task<IResult> CreateAsync(HttpContext httpContext, ISender sender, CancellationToken cancellationToken)
  {
    (JsonObject? bodyJsonObject, bool malformed) = await AgenticCheckoutHttp.ReadBodyAsync(httpContext.Request, cancellationToken).ConfigureAwait(false);
    if (malformed)
    {
      return Error(StatusCodes.Status400BadRequest, "invalid_request", "The body must be a JSON object with line_items.");
    }

    CreateCheckoutSession.Command command = new() { Items = AgenticCheckoutHttp.ReadItems(bodyJsonObject?["line_items"] as JsonArray) };
    OneOf<CreateCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender.Send(command, cancellationToken).ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView, StatusCodes.Status201Created), sharedProblemDetails => Problem(sharedProblemDetails));
  }

  private static async Task<IResult> GetAsync(HttpContext httpContext, string id, ISender sender, CancellationToken cancellationToken)
  {
    if (!CheckoutSessionId.TryParse(id, CultureInfo.InvariantCulture, out CheckoutSessionId checkoutSessionId))
    {
      return NotFound();
    }

    OneOf<GetCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender
      .Send(new GetCheckoutSession.Query { CheckoutSessionId = checkoutSessionId }, cancellationToken)
      .ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView), sharedProblemDetails => Problem(sharedProblemDetails));
  }

  private static async Task<IResult> UpdateAsync(HttpContext httpContext, string id, ISender sender, CancellationToken cancellationToken)
  {
    if (!CheckoutSessionId.TryParse(id, CultureInfo.InvariantCulture, out CheckoutSessionId checkoutSessionId))
    {
      return NotFound();
    }

    (JsonObject? bodyJsonObject, bool malformed) = await AgenticCheckoutHttp.ReadBodyAsync(httpContext.Request, cancellationToken).ConfigureAwait(false);
    if (malformed)
    {
      return Error(StatusCodes.Status400BadRequest, "invalid_request", "The body must be a JSON object with line_items.");
    }

    UpdateCheckoutSession.Command command = new()
    {
      CheckoutSessionId = checkoutSessionId,
      Items = AgenticCheckoutHttp.ReadItems(bodyJsonObject?["line_items"] as JsonArray),
    };
    OneOf<UpdateCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender.Send(command, cancellationToken).ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView), sharedProblemDetails => Problem(sharedProblemDetails));
  }

  private static async Task<IResult> CompleteAsync(HttpContext httpContext, string id, ISender sender, CancellationToken cancellationToken)
  {
    if (!CheckoutSessionId.TryParse(id, CultureInfo.InvariantCulture, out CheckoutSessionId checkoutSessionId))
    {
      return NotFound();
    }

    (JsonObject? bodyJsonObject, bool malformed) = await AgenticCheckoutHttp.ReadBodyAsync(httpContext.Request, cancellationToken).ConfigureAwait(false);
    if (malformed)
    {
      return Error(StatusCodes.Status400BadRequest, "invalid_request", "The body must be a JSON object.");
    }

    var paymentDataJsonObject = bodyJsonObject?["payment_data"] as JsonObject;
    string? token = AgenticCheckoutHttp.ReadString((paymentDataJsonObject?["credential"] as JsonObject)?["token"])
      ?? AgenticCheckoutHttp.ReadString(paymentDataJsonObject?["token"]);
    CompleteCheckoutSession.Command command = new() { CheckoutSessionId = checkoutSessionId, PaymentToken = token };
    OneOf<CompleteCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender.Send(command, cancellationToken).ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView), sharedProblemDetails => Problem(sharedProblemDetails));
  }

  private static async Task<IResult> CancelAsync(HttpContext httpContext, string id, ISender sender, CancellationToken cancellationToken)
  {
    if (!CheckoutSessionId.TryParse(id, CultureInfo.InvariantCulture, out CheckoutSessionId checkoutSessionId))
    {
      return NotFound();
    }

    OneOf<CancelCheckoutSession.Response, SharedProblemDetails> resultOneOf = await sender
      .Send(new CancelCheckoutSession.Command { CheckoutSessionId = checkoutSessionId }, cancellationToken)
      .ConfigureAwait(false);
    return resultOneOf.Match(response => Session(httpContext, response.CheckoutSessionView), sharedProblemDetails => Problem(sharedProblemDetails));
  }

  public static string Status(CheckoutSessionStatus checkoutSessionStatus) =>
    checkoutSessionStatus switch
    {
      CheckoutSessionStatus.ReadyForPayment => "ready_for_complete",
      CheckoutSessionStatus.CompleteInProgress => "complete_in_progress",
      CheckoutSessionStatus.Completed => "completed",
      CheckoutSessionStatus.Canceled => "canceled",
      _ => "incomplete",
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
            ["title"] = checkoutLineItemView.Title,
            ["price"] = checkoutLineItemView.UnitAmountMinor,
          },
          ["quantity"] = checkoutLineItemView.Quantity,
          ["totals"] = Totals(checkoutLineItemView.AmountMinor),
        }
      );
    }

    JsonObject sessionJsonObject = new()
    {
      ["ucp"] = SessionEnvelope(httpContext.RequestServices.GetRequiredService<IOptions<CheckoutOptions>>().Value),
      ["id"] = checkoutSessionView.CheckoutSessionId.ToString(),
      ["status"] = Status(checkoutSessionView.CheckoutSessionStatus),
      ["currency"] = checkoutSessionView.Currency,
      ["line_items"] = lineItemsJsonArray,
      ["totals"] = Totals(checkoutSessionView.TotalMinor),
      ["links"] = new JsonArray
      (
        new JsonObject { ["type"] = "self", ["url"] = sessionUrl }
      ),
      ["payment"] = new JsonObject
      {
        ["handlers"] = AgenticCheckoutHttp.Strings("x402"),
        ["instruments"] = new JsonArray(),
      },
      ["messages"] = new JsonArray(),
      ["expires_at"] = checkoutSessionView.ExpiresAt.ToString("O", CultureInfo.InvariantCulture),
    };

    if (checkoutSessionView.CheckoutSessionStatus is CheckoutSessionStatus.Completed)
    {
      sessionJsonObject["order"] = new JsonObject
      {
        ["id"] = checkoutSessionView.CheckoutSessionId.ToString(),
        ["permalink_url"] = sessionUrl,
        ["payment_transaction"] = checkoutSessionView.PaymentTransaction,
        ["credits_granted"] = checkoutSessionView.CreditsGranted,
      };
    }

    return AgenticCheckoutHttp.Json(sessionJsonObject, statusCode);
  }

  private static JsonArray Totals(long amountMinor) =>
    new
    (
      new JsonObject { ["type"] = "subtotal", ["amount"] = amountMinor },
      new JsonObject { ["type"] = "total", ["amount"] = amountMinor }
    );

  private static JsonObject SessionEnvelope(CheckoutOptions checkoutOptions) =>
    new()
    {
      ["version"] = Version,
      ["capabilities"] = Capability(),
      ["payment_handlers"] = PaymentHandlers(checkoutOptions),
    };

  private static JsonObject ErrorEnvelope() =>
    new()
    {
      ["version"] = Version,
      ["status"] = "error",
      ["capabilities"] = Capability(),
    };

  private static JsonObject Capability() =>
    new()
    {
      [CheckoutCapability] = new JsonArray(new JsonObject { ["version"] = Version }),
    };

  private static IResult Problem(SharedProblemDetails sharedProblemDetails) =>
    Error
    (
      sharedProblemDetails.Status ?? StatusCodes.Status500InternalServerError,
      AgenticCheckoutHttp.ErrorCode(sharedProblemDetails) ?? "invalid_request",
      sharedProblemDetails.Detail ?? sharedProblemDetails.Title ?? "Checkout failed."
    );

  private static IResult NotFound() =>
    Error(StatusCodes.Status404NotFound, CheckoutService.ErrorNotFound, "No checkout session has this id.");

  private static IResult Error(int statusCode, string code, string content)
  {
    JsonObject errorJsonObject = new()
    {
      ["ucp"] = ErrorEnvelope(),
      ["messages"] = new JsonArray
      (
        new JsonObject
        {
          ["type"] = "error",
          ["code"] = code,
          ["content"] = content,
          ["severity"] = statusCode is StatusCodes.Status402PaymentRequired or StatusCodes.Status409Conflict ? "requires_buyer_input" : "recoverable",
        }
      ),
    };
    return AgenticCheckoutHttp.Json(errorJsonObject, statusCode);
  }
}
