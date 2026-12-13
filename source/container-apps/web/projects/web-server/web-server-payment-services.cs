#region Purpose
// TimeWarp.402 demo services: the in-memory credit ledger, the facilitator client, and the payment gates.
#endregion

#region Design
// Free and discovery routes never resolve these gates; only the tip and metered handlers do.
// SettlementFundingService and MeteredCapabilityGate are scoped because postgres swaps
// IPrincipalStore to the scoped EfPrincipalStore (no captive dependency).
// ConfigureServices: in-memory ledger, facilitator, and gates for the tip and metered demos.
// The facilitator base prefers tip options, then metered options, then the public testnet facilitator.
// MPP (task 575-007): the evm method reads receipts over JSON-RPC through the named HttpClient
// EvmRpcHttpClientName (10 s timeout, a client per call). The consume-once store is in-memory,
// like the credit ledger. The challenge binding secret is configuration Mpp:ChallengeSecret
// (a replica-shared secret from a vault in production); without it a random per-process key is
// used, which is right for one instance and for tests. PaymentGate gets the MppRail; each
// resource's options decide whether MPP is offered.
// Lightning (task 575-009): the lightning method gets its invoices from NwcClient, a receive-only
// NIP-47 client over WebSocket relays (one connection per call, so no socket outlives a request).
// The method is always registered; a surface offers it only when its MppSettings:Lightning has an
// NWC connection, and the connection secret lives in that options section, never here.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class WebServerPaymentServices
{
  internal const string EvmRpcHttpClientName = "mpp-evm-rpc";

  internal const string ChallengeSecretKey = "Mpp:ChallengeSecret";

  internal static void ConfigureServices(IServiceCollection serviceCollection)
  {
    serviceCollection.AddSingleton<ICreditLedger, InMemoryCreditLedger>();
    serviceCollection.AddSingleton<IFacilitatorClient>(static serviceProvider =>
    {
      TipOptions tipOptions = serviceProvider.GetRequiredService<IOptions<TipOptions>>().Value;
      MeteredCapabilityOptions meteredCapabilityOptions = serviceProvider
        .GetRequiredService<IOptions<MeteredCapabilityOptions>>()
        .Value;
      string facilitatorBase =
        !string.IsNullOrWhiteSpace(tipOptions.FacilitatorBase) ? tipOptions.FacilitatorBase
        : !string.IsNullOrWhiteSpace(meteredCapabilityOptions.FacilitatorBase) ? meteredCapabilityOptions.FacilitatorBase
        : FacilitatorUrls.X402Org;
      return new HttpFacilitatorClient(facilitatorBase);
    });
    serviceCollection.AddHttpClient(EvmRpcHttpClientName, static httpClient => httpClient.Timeout = TimeSpan.FromSeconds(10));
    serviceCollection.AddSingleton<IEvmReceiptReader>(static serviceProvider =>
    {
      IHttpClientFactory httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
      return new JsonRpcEvmReceiptReader(() => httpClientFactory.CreateClient(EvmRpcHttpClientName));
    });
    serviceCollection.AddSingleton<IMppMethod, EvmChargeMethod>();
    serviceCollection.AddSingleton<INostrRelayConnector, WebSocketNostrRelayConnector>();
    serviceCollection.AddSingleton<INwcClient>(static serviceProvider => new NwcClient(
      serviceProvider.GetRequiredService<INostrRelayConnector>(),
      serviceProvider.GetRequiredService<TimeProvider>()));
    serviceCollection.AddSingleton<IMppMethod, LightningChargeMethod>();
    serviceCollection.AddSingleton<IPaymentReferenceStore, InMemoryPaymentReferenceStore>();
    serviceCollection.AddSingleton(static serviceProvider =>
    {
      string? secret = serviceProvider.GetRequiredService<IConfiguration>()[ChallengeSecretKey];
      return string.IsNullOrWhiteSpace(secret) ? MppChallengeBinder.CreateEphemeral() : MppChallengeBinder.FromSecret(secret);
    });
    serviceCollection.AddSingleton<MppRail>();
    serviceCollection.AddSingleton(static serviceProvider => new PaymentGate(
      serviceProvider.GetRequiredService<IFacilitatorClient>(),
      serviceProvider.GetRequiredService<MppRail>()));
    serviceCollection.AddScoped<SettlementFundingService>();
    serviceCollection.AddScoped<MeteredCapabilityGate>();
  }
}
