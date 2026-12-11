#region Purpose
// Server-side handler that lists the agentic checkout offer catalog.
#endregion

#region Design
// The catalog is DigitalOfferCatalog; PaymentEnabled is CheckoutOptions.Enabled, read through
// CheckoutService so the catalog and complete agree on whether payment is on.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

using static TimeWarp.Architecture.Features.AgenticCheckout.GetCheckoutOffers;

public sealed partial class GetCheckoutOffers
{
  public class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly CheckoutService CheckoutService;

    public Handler(CheckoutService checkoutService)
    {
      CheckoutService = checkoutService;
    }

    public ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Query query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      return ValueTask.FromResult<OneOf<Response, SharedProblemDetails>>(new Response(DigitalOfferCatalog.ToViews(), DigitalOfferCatalog.Currency, CheckoutService.PaymentEnabled));
    }
  }
}
