#region Purpose
// Server-side handler that reads one agentic checkout session.
#endregion

#region Design
// Thin: CheckoutService owns the lifecycle and the problem codes; this handler wraps its session
// view in the operation's Response.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

using static TimeWarp.Architecture.Features.AgenticCheckout.GetCheckoutSession;

public sealed partial class GetCheckoutSession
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
      return ValueTask.FromResult(CheckoutService.Get(query.CheckoutSessionId).Match<OneOf<Response, SharedProblemDetails>>(static checkoutSessionView => new Response(checkoutSessionView), static sharedProblemDetails => sharedProblemDetails));
    }
  }
}
