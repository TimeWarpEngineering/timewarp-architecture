#region Purpose
// TimeWarp.402 demo services: the in-memory credit ledger, the facilitator client, and the payment gates.
#endregion

#region Design
// Free and discovery routes never resolve these gates; only the tip and metered handlers do.
// SettlementFundingService and MeteredCapabilityGate are scoped because postgres swaps
// IPrincipalStore to the scoped EfPrincipalStore (no captive dependency).
// ConfigureServices: in-memory ledger, facilitator, and gates for the tip and metered demos.
// The facilitator base prefers tip options, then metered options, then the public testnet facilitator.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class WebServerPaymentServices
{
  internal static void ConfigureServices(IServiceCollection serviceCollection)
  {
    serviceCollection.AddSingleton<ICreditLedger, InMemoryCreditLedger>();
    serviceCollection.AddSingleton<IFacilitatorClient>(static serviceProvider =>
    {
      TipOptions tip = serviceProvider.GetRequiredService<IOptions<TipOptions>>().Value;
      MeteredCapabilityOptions metered = serviceProvider
        .GetRequiredService<IOptions<MeteredCapabilityOptions>>()
        .Value;
      string facilitatorBase =
        !string.IsNullOrWhiteSpace(tip.FacilitatorBase) ? tip.FacilitatorBase
        : !string.IsNullOrWhiteSpace(metered.FacilitatorBase) ? metered.FacilitatorBase
        : FacilitatorUrls.X402Org;
      return new HttpFacilitatorClient(facilitatorBase);
    });
    serviceCollection.AddSingleton<PaymentGate>();
    serviceCollection.AddScoped<SettlementFundingService>();
    serviceCollection.AddScoped<MeteredCapabilityGate>();
  }
}
