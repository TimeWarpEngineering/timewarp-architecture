#region Purpose
// Endpoint-centric contract for the public digital-offer catalog an agent can buy through checkout.
#endregion

#region Design
// Anonymous read: the catalog is public, like the tip jar. PaymentEnabled says whether completing
// a session can take payment on this deployment (false means complete answers 503, never 402),
// so an agent can stop before it builds a cart. No query parameters: the catalog is small.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

[ApiEndpoint]
[EndpointAllowAnonymous("Public digital-offer catalog for agentic checkout; reading it needs no identity or payment.")]
public static partial class GetCheckoutOffers
{
  [ApiRoute("api/checkout/offers", HttpVerb.Get)]
  [Operation("checkout-offers.list", Description = "List the digital offers an agent can buy through checkout.", Group = "checkout")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed class Response
  {
    [Description("The offers, in catalog order.")]
    public IReadOnlyList<CheckoutOfferView> Offers { get; }

    [Description("ISO 4217 currency code of every price.")]
    public string Currency { get; }

    [Description("True when completing a session can take payment here; false means complete answers 503.")]
    public bool PaymentEnabled { get; }

    public Response(IReadOnlyList<CheckoutOfferView> offers, string currency, bool paymentEnabled)
    {
      Offers = Guard.Against.NullOrEmpty(offers).ToList();
      Currency = Guard.Against.NullOrEmpty(currency);
      PaymentEnabled = paymentEnabled;
    }
  }
}
