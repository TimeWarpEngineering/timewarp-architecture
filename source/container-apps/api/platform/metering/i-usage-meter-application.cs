#region Purpose
// Port the api-server metering seam reports each metered agent-plane call to.
#endregion

#region Design
// Task 309, the seam task 118 builds on (api = agent plane; quote, pay, job, and ship nouns stay
// with 118). MeteringPipelineBehavior calls RecordAsync once per call whose [Operation] name is in
// MeteringOptions:Operations, after the handler returns or throws. The template registers
// NoOpUsageMeter; a product registers its own meter (a credit-ledger debit, a usage counter for
// billing) with this interface, and nothing else changes. Payment itself (a 402, a ledger check)
// stays at the endpoint, through PaymentGate or MeteredCapabilityGate: a generic pipeline cannot
// shape a 402 for an arbitrary response type, so this seam records consumption and does not
// gate it. The caller's principal is not passed: a meter that needs it reads IAgentCallerContext
// (scoped) itself.
#endregion

namespace TimeWarp.Architecture.Abstractions;

public interface IUsageMeter
{
  ValueTask RecordAsync(MeteredCall meteredCall, CancellationToken cancellationToken);
}
