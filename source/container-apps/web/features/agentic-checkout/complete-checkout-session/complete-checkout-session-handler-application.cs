#region Purpose
// Server-side handler that pays for an agentic checkout session with x402 and completes it.
#endregion

#region Design
// Thin: CheckoutService owns the lifecycle and the problem codes; this handler wraps its session
// view in the operation's Response.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

using static TimeWarp.Architecture.Features.AgenticCheckout.CompleteCheckoutSession;

public sealed partial class CompleteCheckoutSession
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly CheckoutService CheckoutService;

    public Handler(CheckoutService checkoutService)
    {
      CheckoutService = checkoutService;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      OneOf<CheckoutSessionView, SharedProblemDetails> outcomeOneOf = await CheckoutService
        .CompleteAsync(command.CheckoutSessionId, command.PaymentToken, cancellationToken)
        .ConfigureAwait(false);
      return outcomeOneOf.Match<OneOf<Response, SharedProblemDetails>>(static checkoutSessionView => new Response(checkoutSessionView), static sharedProblemDetails => sharedProblemDetails);
    }
  }
}
