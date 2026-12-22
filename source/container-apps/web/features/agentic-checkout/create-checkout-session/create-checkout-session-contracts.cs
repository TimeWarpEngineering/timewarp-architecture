#region Purpose
// Endpoint-centric contract that opens an agentic checkout session for a cart of digital offers.
#endregion

#region Design
// Anonymous: an agent can shop without an account; payment happens at complete. The session
// lives in memory for CheckoutOptions.SessionLifetimeMinutes. An unknown offer id is 400
// unknown_offer; a full session store is 503 checkout_busy. The UCP and ACP adapters send this
// command, so one handler opens every session.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

[ApiEndpoint]
[EndpointAllowAnonymous("Agentic checkout is open to any agent; payment, not identity, completes a session.")]
public static partial class CreateCheckoutSession
{
  [ApiRoute("api/checkout/sessions", HttpVerb.Post)]
  [Operation("checkout-sessions.create", Description = "Open a checkout session for a cart of digital offers.", Group = "checkout")]
  public sealed partial class Command : IApiRequest, ICheckoutItems, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    public List<CheckoutItem> Items { get; set; } = null!;
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command).SetValidator(new CheckoutItemsValidator());
    }
  }

  public sealed class Response
  {
    [Description("The new session, ready for payment.")]
    public CheckoutSessionView CheckoutSessionView { get; }

    public Response(CheckoutSessionView checkoutSessionView)
    {
      CheckoutSessionView = Guard.Against.Null(checkoutSessionView);
    }
  }
}
