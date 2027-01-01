#region Purpose
// TimeWarp.402 demo services: the credit ledger and MPP consume-once store, the facilitator client, the challenge secret, and the payment gates.
#endregion

#region Design
// Free and discovery routes never resolve these gates; only the tip and metered handlers do.
// SettlementFundingService and MeteredCapabilityGate are scoped because postgres swaps
// IPrincipalStore to the scoped EfPrincipalStore (no captive dependency).
// ConfigureServices: credit ledger, facilitator, and gates for the tip and metered demos.
// The facilitator base prefers tip options, then metered options, then the public testnet facilitator.
// Payment state (task 608): the credit ledger and the MPP consume-once store are TryAdd'ed as the
// in-memory singletons. PostgresDbModule runs first and, when a connection string is present, has
// already registered the scoped EfCreditLedger and EfPaymentReferenceStore, so every replica
// shares one balance per principal and one spent-reference set and a restart keeps paid credits.
// With the postgres flag off, or no connection, the in-memory stores stay (one instance, tests).
// MppRail and PaymentGate are scoped so they can take the scoped EF store; their consumers
// (handlers, CheckoutService, MeteredCapabilityGate) are scoped or per request already.
// MPP (task 575-007): the evm method reads receipts over JSON-RPC through the named HttpClient
// EvmRpcHttpClientName (10 s timeout, a client per call). The challenge binding key is
// MppChallengeOptions (Mpp:ChallengeSecret, a replica-shared secret from the deployment's secret
// store). MppChallengeOptionsStartupValidator fails boot outside Development when a payment
// surface turns MPP on and the secret is missing, and in every environment when it is shorter than
// 32 bytes; Development keeps the random per-process key. PaymentGate gets the MppRail; each
// resource's options decide whether MPP is offered.
// Lightning (task 575-009): the lightning method gets its invoices from NwcClient, a receive-only
// NIP-47 client over WebSocket relays (one connection per call, so no socket outlives a request).
// The method is always registered; a surface offers it only when its MppSettings:Lightning has an
// NWC connection, and the connection secret lives in that options section, never here.
// Invoice cap (task 609): the registered lightning IMppMethod is LightningInvoiceLimiter around
// LightningChargeMethod, so a 402 makes an invoice only within AbuseRateLimitOptions:LightningInvoice
// (a per-IP window and an in-flight cap); a denied permit leaves lightning out of that 402.
// x402 Lightning (task 309): LightningExactScheme is scoped (it takes the scoped consume-once
// store) and reuses the same INwcClient; the limiter singleton is also its ILightningInvoicePermit,
// so both rails share one invoice cap. PaymentGate gets the scheme; a surface offers the bip122
// accept only when its options carry LightningExactOptions (today the tip's LightningSettings).
// Stripe Checkout, the billing portal, and webhook intake do not register here (task 727).
// The billing host calls this ledger and SettlementFundingService. It must not replace them.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class WebServerPaymentServices
{
  internal const string EvmRpcHttpClientName = "mpp-evm-rpc";

  internal static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection.TryAddSingleton<ICreditLedger, InMemoryCreditLedger>();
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
    serviceCollection.AddHttpContextAccessor();
    serviceCollection.AddSingleton<LightningChargeMethod>();
    serviceCollection.AddSingleton<LightningInvoiceLimiter>();
    serviceCollection.AddSingleton<IMppMethod>(static serviceProvider => serviceProvider.GetRequiredService<LightningInvoiceLimiter>());
    serviceCollection.AddSingleton<ILightningInvoicePermit>(static serviceProvider => serviceProvider.GetRequiredService<LightningInvoiceLimiter>());
    serviceCollection.TryAddSingleton<IPaymentReferenceStore, InMemoryPaymentReferenceStore>();
    serviceCollection.AddSingleton<IValidateOptions<MppChallengeOptions>>(static serviceProvider =>
      new MppChallengeOptionsStartupValidator(
        serviceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment(),
        () => MppChallengeOptionsStartupValidator.AnySurfaceEnabled(
          serviceProvider.GetRequiredService<IOptions<TipOptions>>().Value.MppSettings,
          serviceProvider.GetRequiredService<IOptions<MeteredCapabilityOptions>>().Value.MppSettings,
          serviceProvider.GetRequiredService<IOptions<CheckoutOptions>>().Value.MppSettings)));
    serviceCollection.AddOptions<MppChallengeOptions>()
      .Bind(configuration.GetSection(MppChallengeOptions.SectionKey))
      .ValidateOnStart();
    serviceCollection.AddSingleton(static serviceProvider =>
      serviceProvider.GetRequiredService<IOptions<MppChallengeOptions>>().Value.CreateBinder());
    serviceCollection.AddScoped<MppRail>();
    serviceCollection.AddScoped(static serviceProvider => new LightningExactScheme(
      serviceProvider.GetRequiredService<INwcClient>(),
      serviceProvider.GetRequiredService<IPaymentReferenceStore>(),
      serviceProvider.GetRequiredService<ILightningInvoicePermit>(),
      serviceProvider.GetRequiredService<TimeProvider>(),
      serviceProvider.GetRequiredService<ILogger<LightningExactScheme>>()));
    serviceCollection.AddScoped(static serviceProvider => new PaymentGate(
      serviceProvider.GetRequiredService<IFacilitatorClient>(),
      serviceProvider.GetRequiredService<MppRail>(),
      serviceProvider.GetRequiredService<LightningExactScheme>()));
    serviceCollection.AddScoped<SettlementFundingService>();
    serviceCollection.AddScoped<MeteredCapabilityGate>();
  }
}
