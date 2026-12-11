#region Purpose
// Server-side handler that replaces the cart of an open agentic checkout session.
#endregion

#region Design
// Thin: CheckoutService owns the lifecycle and the problem codes; this handler wraps its session
// view in the operation's Response.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

using static TimeWarp.Architecture.Features.AgenticCheckout.UpdateCheckoutSession;

public sealed partial class UpdateCheckoutSession
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly CheckoutService CheckoutService;

    public Handler(CheckoutService checkoutService)
    {
      CheckoutService = checkoutService;
    }

    public ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      return ValueTask.FromResult(CheckoutService.Update(command.CheckoutSessionId, command.Items).Match<OneOf<Response, SharedProblemDetails>>(static checkoutSessionView => new Response(checkoutSessionView), static sharedProblemDetails => sharedProblemDetails));
    }
  }
}
