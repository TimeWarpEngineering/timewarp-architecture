#region Purpose
// Shared test doubles for the agentic checkout runfiles: the in-test x402 facilitator and an agent signing key.
#endregion

#region Design
// Support file pulled in with #:include by agentic-checkout-tests.cs and credit-pack-checkout-tests.cs;
// the web-jaribu-tests aggregator compiles it once. Names are fully qualified so the file has no
// using directives: it compiles both alone inside a runfile and inside the aggregator.
// CheckoutMockFacilitatorClient: verify + settle fail until Settle(), which makes both succeed with a
// fresh transaction id (so each settled complete has its own ledger receipt); it counts calls so a
// test can prove no charge happened. CheckoutAgentKey: an in-memory P-256 key that signs the agent-key
// registration and token-issuance ceremony challenges, so a test can mint a real agent bearer, and
// signs the per-request DPoP proof that bound bearer needs (CreateDPoPProof).
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

internal sealed class CheckoutMockFacilitatorClient : TimeWarp.X402.IFacilitatorClient
{
  public TimeWarp.X402.FacilitatorVerifyResult FacilitatorVerifyResult { get; set; } = new() { IsValid = false, InvalidReason = "invalid_payload" };

  public TimeWarp.X402.FacilitatorSettleResult FacilitatorSettleResult { get; set; } = new() { Success = false, ErrorReason = "not_implemented", Network = "eip155:84532" };

  public int VerifyCalls { get; private set; }

  public int SettleCalls { get; private set; }

  public void Reset()
  {
    VerifyCalls = 0;
    SettleCalls = 0;
    FacilitatorVerifyResult = new TimeWarp.X402.FacilitatorVerifyResult { IsValid = false, InvalidReason = "invalid_payload" };
    FacilitatorSettleResult = new TimeWarp.X402.FacilitatorSettleResult { Success = false, ErrorReason = "not_implemented", Network = "eip155:84532" };
  }

  public void Settle()
  {
    FacilitatorVerifyResult = new TimeWarp.X402.FacilitatorVerifyResult { IsValid = true };
    FacilitatorSettleResult = new TimeWarp.X402.FacilitatorSettleResult
    {
      Success = true,
      Transaction = $"0xcheckout-{Guid.NewGuid():N}",
      Network = "eip155:84532",
      Payer = "0x000000000000000000000000000000000000dEaD",
    };
  }

  public Task<TimeWarp.X402.FacilitatorSupported> GetSupportedAsync(CancellationToken cancellationToken = default) =>
    Task.FromResult
    (
      new TimeWarp.X402.FacilitatorSupported
      {
        Kinds = [new TimeWarp.X402.FacilitatorKind { X402Version = 2, Scheme = "exact", Network = "eip155:84532" }],
      }
    );

  public Task<TimeWarp.X402.FacilitatorVerifyResult> VerifyAsync(TimeWarp.X402.FacilitatorPaymentRequest facilitatorPaymentRequest, CancellationToken cancellationToken = default)
  {
    VerifyCalls++;
    return Task.FromResult(FacilitatorVerifyResult);
  }

  public Task<TimeWarp.X402.FacilitatorSettleResult> SettleAsync(TimeWarp.X402.FacilitatorPaymentRequest facilitatorPaymentRequest, CancellationToken cancellationToken = default)
  {
    SettleCalls++;
    return Task.FromResult(FacilitatorSettleResult);
  }
}

internal sealed class CheckoutAgentKey
{
  private readonly System.Security.Cryptography.ECParameters PrivateEcParameters;

  public CheckoutAgentKey()
  {
    using var ecdsa = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
    PrivateEcParameters = ecdsa.ExportParameters(includePrivateParameters: true);
  }

  public byte[] SpkiPublicKey
  {
    get
    {
      using var ecdsa = System.Security.Cryptography.ECDsa.Create(PrivateEcParameters);
      return ecdsa.ExportSubjectPublicKeyInfo();
    }
  }

  public byte[] Sign(TimeWarp.Identity.AgentKeyCeremonyType agentKeyCeremonyType, byte[] challenge)
  {
    using var ecdsa = System.Security.Cryptography.ECDsa.Create(PrivateEcParameters);
    return ecdsa.SignData
    (
      TimeWarp.Identity.AgentKeyProof.BuildSignedData(agentKeyCeremonyType, challenge),
      System.Security.Cryptography.HashAlgorithmName.SHA256,
      System.Security.Cryptography.DSASignatureFormat.Rfc3279DerSequence
    );
  }

  public string CreateDPoPProof(string httpMethod, System.Uri requestUri, string accessToken)
  {
    using var ecdsa = System.Security.Cryptography.ECDsa.Create(PrivateEcParameters);
    using var agentKeyPair = TimeWarp.Identity.AgentKeyPair.FromPem(ecdsa.ExportPkcs8PrivateKeyPem());
    return TimeWarp.Identity.DPoPProof.Create(agentKeyPair, httpMethod, TimeWarp.Identity.DPoPProof.Htu(requestUri), accessToken);
  }
}
