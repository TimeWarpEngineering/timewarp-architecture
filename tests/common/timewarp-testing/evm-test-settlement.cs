#region Purpose
// Exercise the real EVM method with offline facilitator and receipt responses in each paid host route.
#endregion

#if(web)
namespace TimeWarp.Architecture.Testing;

public sealed class EvmTestSettlement : IFacilitatorClient, IEvmReceiptReader
{
  private string Hash = "0x" + Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
  private string Amount = "100000";
  private int Calls;

  public void Register(IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    serviceCollection.Remove(serviceCollection.Single(static serviceDescriptor => serviceDescriptor.ImplementationType == typeof(EvmChargeMethod)));
    serviceCollection.AddSingleton<IMppMethod>(new EvmChargeMethod(this, this, TimeProvider.System));
  }

  public void Prepare(string hash, string amount)
  {
    Hash = hash;
    Amount = amount;
  }

  public async Task CheckRefusalsAsync(Func<string?, Task<HttpResponseMessage>> send, MppChallenge mppChallenge)
  {
    ArgumentNullException.ThrowIfNull(send);
    int calls = Calls;
    using HttpResponseMessage otherHttpResponseMessage = await send(null).ConfigureAwait(false);
    MppChallenge otherMppChallenge = EvmTestWallet.Challenge(otherHttpResponseMessage);
    otherMppChallenge.Id.ShouldNotBe(mppChallenge.Id);
    MppCredential mppCredential = MppCredential.TryParse(EvmTestWallet.Credential(mppChallenge), out _)!;
    JsonObject payloadJsonObject = JsonNode.Parse(mppCredential.Payload.GetRawText())!.AsObject();
    List<string> invalid =
    [
      MppCredential.Encode(otherMppChallenge, payloadJsonObject),
      MppCredential.Encode(mppChallenge, payloadJsonObject, "did:pkh:eip155:84532:" + EvmNetworks.BaseMainnetUsdc),
      EvmTestWallet.Credential(mppChallenge, wrongSigner: true),
      EvmTestWallet.Credential(mppChallenge, chainId: EvmNetworks.BaseMainnetChainId),
      EvmTestWallet.Credential(mppChallenge, token: EvmNetworks.BaseMainnetUsdc),
      EvmTestWallet.Credential(mppChallenge, deadline: 1),
      EvmTestWallet.Credential(mppChallenge, value: "1"),
      EvmTestWallet.Credential(mppChallenge, payTo: EvmTestWallet.Payer),
      MppCredential.Encode(otherMppChallenge, new JsonObject { ["type"] = "hash", ["hash"] = Hash }, mppCredential.Source),
    ];
    payloadJsonObject.Remove("signature");
    invalid.Add(MppCredential.Encode(mppChallenge, payloadJsonObject));
    payloadJsonObject["signature"] = "0xgarbage";
    invalid.Add(MppCredential.Encode(mppChallenge, payloadJsonObject));
    foreach (string credential in invalid)
    {
      using HttpResponseMessage rejectedHttpResponseMessage = await send(credential).ConfigureAwait(false);
      rejectedHttpResponseMessage.StatusCode.ShouldBe(System.Net.HttpStatusCode.PaymentRequired);
      rejectedHttpResponseMessage.Headers.Contains(MppHeaders.PaymentReceipt).ShouldBeFalse();
    }

    Calls.ShouldBe(calls);
  }

  public Task<FacilitatorSupported> GetSupportedAsync(CancellationToken cancellationToken = default) =>
    Task.FromResult(new FacilitatorSupported());

  public Task<FacilitatorVerifyResult> VerifyAsync(FacilitatorPaymentRequest facilitatorPaymentRequest, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(facilitatorPaymentRequest);
    Calls++;
    facilitatorPaymentRequest.PaymentPayload.GetProperty("payload").GetProperty("authorization").GetProperty("from").GetString().ShouldBe(EvmTestWallet.Payer);
    facilitatorPaymentRequest.PaymentRequirements.GetProperty("scheme").GetString().ShouldBe("exact");
    return Task.FromResult(new FacilitatorVerifyResult { IsValid = true });
  }

  public Task<FacilitatorSettleResult> SettleAsync(FacilitatorPaymentRequest facilitatorPaymentRequest, CancellationToken cancellationToken = default) =>
    Task.FromResult(new FacilitatorSettleResult { Success = true, Network = "eip155:84532", Transaction = Hash, Payer = EvmTestWallet.Payer });

  public Task<EvmTransactionReceipt?> GetReceiptAsync(Uri rpcUri, string transactionHash, CancellationToken cancellationToken = default) =>
    Task.FromResult<EvmTransactionReceipt?>(new EvmTransactionReceipt
    {
      TransactionHash = Hash,
      ChainId = 84532,
      Succeeded = true,
      BlockNumber = 100,
      LatestBlockNumber = 100,
      BlockTimestamp = DateTimeOffset.UtcNow,
      Logs =
      [
        new EvmLog(EvmNetworks.BaseSepoliaUsdc,
          [EvmChargeMethod.TransferTopic, "0x000000000000000000000000" + EvmTestWallet.Payer[2..], "0x" + "dead".PadLeft(64, '0')],
          "0x" + BigInteger.Parse(Amount, CultureInfo.InvariantCulture).ToString("x64", CultureInfo.InvariantCulture)),
      ],
    });
}
#endif
