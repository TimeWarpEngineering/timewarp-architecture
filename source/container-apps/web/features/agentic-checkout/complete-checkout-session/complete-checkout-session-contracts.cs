#region Purpose
// Endpoint-centric contract that pays for an agentic checkout session with x402 and completes it.
#endregion

#region Design
// Payment is TimeWarp.402: PaymentToken (or the PAYMENT-SIGNATURE header when the body omits
// it) is the x402 v2 signed payload for the session total. No payment → 402 with
// PAYMENT-REQUIRED (the challenge's resource is this route for this session). A rejected
// payload → 402 again. Payment disabled or unconfigured → 503, never 402. A cart with a
// metered-API credit pack also needs an agent bearer, so the credit has an owner: without one
// it is 401 agent_bearer_required before any charge. Completed, canceled, or completing is 409.
// ICommand, not IIdempotentCommand: a second call after success is 409, not the same answer.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

[ApiEndpoint]
[EndpointAllowAnonymous("Agentic checkout completion is paid with x402; the payment, not an identity, authorizes it.")]
public static partial class CompleteCheckoutSession
{
  [ApiRoute("api/checkout/sessions/{CheckoutSessionId:CheckoutSessionId}/complete", HttpVerb.Post)]
  [Operation
  (
    "checkout-sessions.complete",
    Description = "Pay for a checkout session with x402 and complete it.",
    Details = "Without a payment the response is 402 with an x402 PAYMENT-REQUIRED challenge for the session total. "
      + "Disabled or unconfigured payment is 503, never 402.",
    Group = "checkout"
  )]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("x402 v2 signed payment payload (base64 JSON). Optional: when absent the PAYMENT-SIGNATURE header is used.")]
    public string? PaymentToken { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public const int MaxPaymentTokenLength = 16384;

    public Validator()
    {
      RuleFor(command => command.CheckoutSessionId).NotEmpty();
      RuleFor(command => command.PaymentToken).MaximumLength(MaxPaymentTokenLength).When(command => command.PaymentToken is not null);
    }
  }

  public sealed class Response
  {
    [Description("The completed session.")]
    public CheckoutSessionView CheckoutSessionView { get; }

    public Response(CheckoutSessionView checkoutSessionView)
    {
      CheckoutSessionView = Guard.Against.Null(checkoutSessionView);
    }
  }
}
