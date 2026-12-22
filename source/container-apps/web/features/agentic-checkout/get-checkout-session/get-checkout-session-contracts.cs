#region Purpose
// Endpoint-centric contract that reads one agentic checkout session.
#endregion

#region Design
// Anonymous: the unguessable session id is the capability, as in UCP and ACP. An unknown or
// expired id is 404. The route id is the whole request.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

[ApiEndpoint]
[EndpointAllowAnonymous("Agentic checkout session read; the unguessable session id is the capability.")]
public static partial class GetCheckoutSession
{
  [ApiRoute("api/checkout/sessions/{CheckoutSessionId:CheckoutSessionId}", HttpVerb.Get)]
  [Operation("checkout-sessions.get", Description = "Read a checkout session.", Group = "checkout")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.CheckoutSessionId).NotEmpty();
    }
  }

  public sealed class Response
  {
    [Description("The session.")]
    public CheckoutSessionView CheckoutSessionView { get; }

    public Response(CheckoutSessionView checkoutSessionView)
    {
      CheckoutSessionView = Guard.Against.Null(checkoutSessionView);
    }
  }
}
