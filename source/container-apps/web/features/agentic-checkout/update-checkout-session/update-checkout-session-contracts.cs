#region Purpose
// Endpoint-centric contract that replaces the cart of an open agentic checkout session.
#endregion

#region Design
// PUT replaces Items whole, so a retry leaves the same cart (IIdempotentCommand). Only a session
// that is ready for payment can change: completed, canceled, or completing is 409.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

[ApiEndpoint]
[EndpointAllowAnonymous("Agentic checkout cart update; the unguessable session id is the capability.")]
public static partial class UpdateCheckoutSession
{
  [ApiRoute("api/checkout/sessions/{CheckoutSessionId:CheckoutSessionId}", HttpVerb.Put)]
  [Operation("checkout-sessions.update", Description = "Replace the cart of an open checkout session.", Group = "checkout")]
  public sealed partial class Command : IApiRequest, ICheckoutItems, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>
  {
    public List<CheckoutItem> Items { get; set; } = null!;
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.CheckoutSessionId).NotEmpty();
      RuleFor(command => command).SetValidator(new CheckoutItemsValidator());
    }
  }

  public sealed class Response
  {
    [Description("The session with its new cart.")]
    public CheckoutSessionView CheckoutSessionView { get; }

    public Response(CheckoutSessionView checkoutSessionView)
    {
      CheckoutSessionView = Guard.Against.Null(checkoutSessionView);
    }
  }
}
