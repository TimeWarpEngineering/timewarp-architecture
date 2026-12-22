#region Purpose
// Writes MPP payment discovery onto the OpenAPI document: x-payment-info on the paid operations, the WWW-Authenticate, Payment-Receipt, and Payment-Authorization headers, payable paths first, and the top-level x-service-info.
#endregion

#region Design
// draft-payment-discovery-01: each payable operation whose surface has MPP on (MppSettings with
// an RpcUri or a Lightning NWC connection, and payment Ready) gets x-payment-info built by
// MppRail.GetOffers
// from the same options the 402 uses, never hand-written JSON, so the offer amount, currency, and
// method match the WWW-Authenticate challenge (a lightning offer is {charge, lightning, amount in
// sats, "sat"}; its invoice exists only in a 402, so discovery never calls the wallet). Checkout's
// total is per session, so its offer
// amount is null (dynamic); the placeholder price only lets the method resolve the currency. The
// 402 response is the one OpenApiPaymentResponses already declares (this runs after it on the
// same operation). The 402 also lists the optional WWW-Authenticate header, the 200 the optional
// Payment-Receipt header, and the request the optional Payment-Authorization header (OpenAPI
// ignores an Authorization header parameter, so the tip's Authorization: Payment form is named in
// the description). A surface with MPP off gets none of these, so the document only advertises a
// rail the 402 really offers. MppRail is scoped (task 608: it can take the scoped EF consume-once
// store), and the transformer gets the root provider, so ReadOffers opens a scope; GetOffers
// touches no store.
// Shape (task 612): one offer is written in the single-offer shorthand (the offer's members
// directly on x-payment-info); two or more are written as {offers: [...]}. Draft-01 says clients
// MUST accept both (servers SHOULD publish offers), but the isitagentready MPP check reads only
// the shorthand: on 2026-12-14 a shorthand document passed and offers-form documents (ours, and
// one whose offers were tempo and stripe) got "no operations with x-payment-info". A multi-method
// operation keeps the offers form. The shorthand holds one offer, so writing it would drop the
// other methods, and draft-01's schema (Appendix D: oneOf, additionalProperties false on both
// branches) forbids shorthand members beside offers. So a scanner that reads only the shorthand
// sees single-method operations and not multi-method ones; every client that follows the draft
// sees every method.
// A document transformer then moves the paths with a payable operation to the front of paths
// (a scanner with a capped read sees them first), and, when MppDiscoveryOptions lists
// categories, writes the top-level x-service-info {categories} (draft-01 section 4.3). A document
// with no x-payment-info gets neither change.
#endregion

namespace TimeWarp.Architecture.Payment;

internal static class OpenApiMppPaymentInfo
{
  internal const string PaymentInfoExtension = "x-payment-info";

  internal const string ServiceInfoExtension = "x-service-info";

  private const string OffersMember = "offers";

  private const string CategoriesMember = "categories";

  private const string DiscoveryRealm = "openapi";

  private const string CheckoutPlaceholderPrice = "$0.01";

  private const string MppChallengeDescription =
    "MPP challenge (draft-httpauth-payment-01): Payment id, realm, method, intent, request (base64url JCS JSON), expires. "
    + "Present when the operation lists x-payment-info. Retry with Authorization: Payment <credential>, or "
    + "Payment-Authorization when the challenge's header parameter names it.";

  private const string MppReceiptDescription =
    "MPP receipt, base64url JSON (method, challengeId, reference, status, timestamp; evm adds chainId, lightning's reference is the payment hash). Present when an MPP credential paid for this call.";

  private const string MppCredentialDescription =
    "MPP Payment credential (Payment <base64url JSON>) when the 402 challenge names Payment-Authorization; "
    + "otherwise send it in Authorization. Optional.";

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddDocumentTransformer(DescribeServiceAsync);
  }

  internal static JsonObject PaymentInfo(IReadOnlyList<MppOffer> mppOffers)
  {
    ArgumentNullException.ThrowIfNull(mppOffers);
    if (mppOffers.Count == 1)
    {
      return mppOffers[0].ToJsonObject();
    }

    JsonArray offersJsonArray = [.. mppOffers.Select(static mppOffer => (JsonNode)mppOffer.ToJsonObject())];
    return new JsonObject { [OffersMember] = offersJsonArray };
  }

  private static Task DescribeServiceAsync
  (
    OpenApiDocument openApiDocument,
    OpenApiDocumentTransformerContext openApiDocumentTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    OpenApiPaths? openApiPaths = openApiDocument.Paths;
    if (openApiPaths?.Any(IsPayable) != true)
    {
      return Task.CompletedTask;
    }

    PayableFirst(openApiDocument, openApiPaths);
    List<string> categories = openApiDocumentTransformerContext.ApplicationServices
      .GetService<IOptions<MppDiscoveryOptions>>()?.Value.Categories ?? [];
    if (categories.Count > 0)
    {
      JsonArray categoriesJsonArray = [.. categories.Select(static category => (JsonNode?)JsonValue.Create(category))];
      openApiDocument.Extensions ??= new Dictionary<string, IOpenApiExtension>();
      openApiDocument.Extensions[ServiceInfoExtension] = new JsonNodeExtension(new JsonObject { [CategoriesMember] = categoriesJsonArray });
    }

    return Task.CompletedTask;
  }

  private static bool IsPayable(KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair) =>
    pathKeyValuePair.Value.Operations?.Values.Any(static openApiOperation => openApiOperation.Extensions?.ContainsKey(PaymentInfoExtension) == true) == true;

  private static void PayableFirst(OpenApiDocument openApiDocument, OpenApiPaths openApiPaths)
  {
    OpenApiPaths orderedOpenApiPaths = new() { Extensions = openApiPaths.Extensions };
    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiPaths.Where(IsPayable))
    {
      orderedOpenApiPaths.Add(pathKeyValuePair.Key, pathKeyValuePair.Value);
    }

    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiPaths.Where(static pathKeyValuePair => !IsPayable(pathKeyValuePair)))
    {
      orderedOpenApiPaths.Add(pathKeyValuePair.Key, pathKeyValuePair.Value);
    }

    openApiDocument.Paths = orderedOpenApiPaths;
  }

  private static IReadOnlyList<MppOffer> ReadOffers(IServiceProvider serviceProvider, bool tip, bool checkout, string checkoutResource)
  {
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    MppRail? mppRail = serviceScope.ServiceProvider.GetService<MppRail>();
    if (mppRail is null)
    {
      return [];
    }

    PaymentOptions paymentOptions;
    if (checkout)
    {
      CheckoutOptions checkoutOptions = serviceProvider.GetRequiredService<IOptions<CheckoutOptions>>().Value;
      paymentOptions = checkoutOptions.ToPaymentOptions(CheckoutPlaceholderPrice, checkoutResource, "Agentic checkout session total", DiscoveryRealm);
    }
    else if (tip)
    {
      paymentOptions = serviceProvider.GetRequiredService<IOptions<TipOptions>>().Value.ToPaymentOptions(DiscoveryRealm);
    }
    else
    {
      paymentOptions = serviceProvider.GetRequiredService<IOptions<MeteredCapabilityOptions>>().Value.ToPaymentOptions(DiscoveryRealm);
    }

    return PaymentConfigEvaluator.Evaluate(paymentOptions).PaymentConfigStatus == PaymentConfigStatus.Ready
      ? mppRail.GetOffers(paymentOptions, dynamicAmount: checkout)
      : [];
  }

  internal static void Document(OpenApiOperation openApiOperation, IServiceProvider serviceProvider, bool tip, bool checkout, string checkoutResource)
  {
    IReadOnlyList<MppOffer> mppOffers = ReadOffers(serviceProvider, tip, checkout, checkoutResource);
    if (mppOffers.Count == 0)
    {
      return;
    }

    openApiOperation.Extensions ??= new Dictionary<string, IOpenApiExtension>();
    openApiOperation.Extensions[PaymentInfoExtension] = new JsonNodeExtension(PaymentInfo(mppOffers));

    openApiOperation.Parameters ??= [];
    if (!openApiOperation.Parameters.Any(static openApiParameter => openApiParameter.In == ParameterLocation.Header && string.Equals(openApiParameter.Name, MppHeaders.PaymentAuthorization, StringComparison.OrdinalIgnoreCase)))
    {
      openApiOperation.Parameters.Add
      (
        new OpenApiParameter
        {
          Name = MppHeaders.PaymentAuthorization,
          In = ParameterLocation.Header,
          Required = false,
          Description = MppCredentialDescription,
          Schema = new OpenApiSchema { Type = JsonSchemaType.String },
        }
      );
    }

    if (openApiOperation.Responses?.TryGetValue("402", out IOpenApiResponse? paymentRequiredOpenApiResponse) == true && paymentRequiredOpenApiResponse is OpenApiResponse paymentRequiredConcreteOpenApiResponse)
    {
      paymentRequiredConcreteOpenApiResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
      paymentRequiredConcreteOpenApiResponse.Headers.TryAdd(MppHeaders.WwwAuthenticate, new OpenApiHeader { Required = false, Description = MppChallengeDescription, Schema = new OpenApiSchema { Type = JsonSchemaType.String } });
    }

    if (openApiOperation.Responses?.TryGetValue("200", out IOpenApiResponse? successOpenApiResponse) == true && successOpenApiResponse is OpenApiResponse successConcreteOpenApiResponse)
    {
      successConcreteOpenApiResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
      successConcreteOpenApiResponse.Headers.TryAdd(MppHeaders.PaymentReceipt, new OpenApiHeader { Required = false, Description = MppReceiptDescription, Schema = new OpenApiSchema { Type = JsonSchemaType.String } });
    }
  }
}
