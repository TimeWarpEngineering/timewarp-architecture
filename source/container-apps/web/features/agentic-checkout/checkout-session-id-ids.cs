#region Purpose
// Stable identity for one agentic checkout session.
#endregion

#region Design
// [TypedId] so a session id cannot be mixed with another Guid id. It compiles into web-ids, which
// web-contracts references, so the neutral routes ({CheckoutSessionId:CheckoutSessionId}), the
// handlers, the in-memory store, and the UCP and ACP adapters share one type. On the wire it is
// the Guid string; the adapters print the same string as the protocol session id.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

[TypedId]
public readonly partial record struct CheckoutSessionId;
