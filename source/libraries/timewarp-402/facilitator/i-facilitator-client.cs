#region Purpose
// Port for x402 facilitator verify/settle/supported — swap x402.org, CDP, or in-test mocks.
#endregion

#region Design
// Mirrors @x402/core FacilitatorClient. The library never holds merchant private keys; facilitators
// verify signed buyer payloads and submit settlement. HTTP implementation uses plain URL + optional
// auth header factory (CDP JWT produced outside this package). Tests inject mocks.
#endregion

namespace TimeWarp.X402;

public interface IFacilitatorClient
{
  Task<FacilitatorSupported> GetSupportedAsync(CancellationToken cancellationToken = default);

  Task<FacilitatorVerifyResult> VerifyAsync(
    FacilitatorPaymentRequest facilitatorPaymentRequest,
    CancellationToken cancellationToken = default);

  Task<FacilitatorSettleResult> SettleAsync(
    FacilitatorPaymentRequest facilitatorPaymentRequest,
    CancellationToken cancellationToken = default);
}
