#region Purpose
// Endpoint-centric contract that cancels an unpaid agentic checkout session.
#endregion

#region Design
// Canceling a canceled session returns it again, so a retry is safe (IIdempotentCommand). A
// completed or completing session cannot be canceled: 409.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

[ApiEndpoint]
[EndpointAllowAnonymous("Agentic checkout cancel; the unguessable session id is the capability.")]
public static partial class CancelCheckoutSession
{
  [ApiRoute("api/checkout/sessions/{CheckoutSessionId:CheckoutSessionId}/cancel", HttpVerb.Post)]
  [Operation("checkout-sessions.cancel", Description = "Cancel an unpaid checkout session.", Group = "checkout")]
  public sealed partial class Command : IApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.CheckoutSessionId).NotEmpty();
    }
  }

  public sealed class Response
  {
    [Description("The canceled session.")]
    public CheckoutSessionView CheckoutSessionView { get; }

    public Response(CheckoutSessionView checkoutSessionView)
    {
      CheckoutSessionView = Guard.Against.Null(checkoutSessionView);
    }
  }
}
