#region Purpose
// CI-safe IFacilitatorClient double for package tests — never hits a live facilitator or chain.
#endregion

#region Design
// Shared across payment-gate, tip-path, and metered-gate suites so every wave-2 exit test uses the
// same mock shape (tip.test.js mockFacilitator: isValid/invalidReason, success/transaction).
// Mutable results allow per-test setup; Reset() clears call counters between cases in shared fixtures.
#endregion

namespace TimeWarp.X402.TestSupport;

internal sealed class MockFacilitator : IFacilitatorClient
{
  public FacilitatorVerifyResult FacilitatorVerifyResult { get; set; } =
    new() { IsValid = false, InvalidReason = "invalid_payload" };

  public FacilitatorSettleResult FacilitatorSettleResult { get; set; } =
    new() { Success = false, ErrorReason = "not_implemented", Network = "eip155:84532" };

  public Action? OnVerify { get; set; }
  public Task<FacilitatorSettleResult>? PendingSettlementTask { get; set; }
  public Action? OnSettle { get; set; }

  public int VerifyCalls { get; private set; }
  public int SettleCalls { get; private set; }
  public int SupportedCalls { get; private set; }

  public FacilitatorPaymentRequest? LastVerifyFacilitatorPaymentRequest { get; private set; }
  public FacilitatorPaymentRequest? LastSettleFacilitatorPaymentRequest { get; private set; }

  public void Reset()
  {
    VerifyCalls = 0;
    SettleCalls = 0;
    SupportedCalls = 0;
    LastVerifyFacilitatorPaymentRequest = null;
    LastSettleFacilitatorPaymentRequest = null;
  }

  public Task<FacilitatorSupported> GetSupportedAsync(CancellationToken cancellationToken = default)
  {
    SupportedCalls++;
    return Task.FromResult(new FacilitatorSupported
    {
      Kinds =
      [
        new FacilitatorKind { X402Version = 2, Scheme = "exact", Network = "eip155:84532" },
      ],
    });
  }

  public Task<FacilitatorVerifyResult> VerifyAsync(
    FacilitatorPaymentRequest facilitatorPaymentRequest,
    CancellationToken cancellationToken = default)
  {
    VerifyCalls++;
    OnVerify?.Invoke();
    LastVerifyFacilitatorPaymentRequest = facilitatorPaymentRequest;
    return Task.FromResult(FacilitatorVerifyResult);
  }

  public Task<FacilitatorSettleResult> SettleAsync(
    FacilitatorPaymentRequest facilitatorPaymentRequest,
    CancellationToken cancellationToken = default)
  {
    SettleCalls++;
    OnSettle?.Invoke();
    cancellationToken.ThrowIfCancellationRequested();
    LastSettleFacilitatorPaymentRequest = facilitatorPaymentRequest;
    return PendingSettlementTask ?? Task.FromResult(FacilitatorSettleResult);
  }
}
