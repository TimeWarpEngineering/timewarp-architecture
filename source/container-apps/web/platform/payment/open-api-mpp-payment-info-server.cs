#region Purpose
// Writes MPP payment discovery onto the paid OpenAPI operations: x-payment-info offers and the WWW-Authenticate, Payment-Receipt, and Payment-Authorization headers.
#endregion

#region Design
// draft-payment-discovery-01: each payable operation whose surface has MPP on (MppSettings with
// an RpcUri or a Lightning NWC connection, and payment Ready) gets x-payment-info {offers: [...]}
// built by MppRail.GetOffers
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
#endregion

namespace TimeWarp.Architecture.Payment;

internal static class OpenApiMppPaymentInfo
{
  internal const string PaymentInfoExtension = "x-payment-info";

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

    JsonArray offersJsonArray = [.. mppOffers.Select(static mppOffer => (JsonNode)mppOffer.ToJsonObject())];
    openApiOperation.Extensions ??= new Dictionary<string, IOpenApiExtension>();
    openApiOperation.Extensions[PaymentInfoExtension] = new JsonNodeExtension(new JsonObject { ["offers"] = offersJsonArray });

    openApiOperation.Parameters ??= [];
    if (!openApiOperation.Parameters.Any(static parameter => parameter.In == ParameterLocation.Header && string.Equals(parameter.Name, MppHeaders.PaymentAuthorization, StringComparison.OrdinalIgnoreCase)))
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
