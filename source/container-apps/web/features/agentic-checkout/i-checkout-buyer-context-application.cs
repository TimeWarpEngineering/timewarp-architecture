#region Purpose
// Port that names the agent paying for a checkout session, when the request carries an agent bearer.
#endregion

#region Design
// Checkout routes are anonymous, so the host's default authentication never runs the agent-token
// scheme for them. Only a cart with a credit pack needs a buyer (the credit needs an owner); the
// server implementation authenticates the agent-token scheme on demand for that case.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

public interface ICheckoutBuyerContext
{
  Task<PrincipalId?> GetAgentPrincipalIdAsync(CancellationToken cancellationToken);
}
