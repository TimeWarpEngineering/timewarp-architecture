#region Purpose
// Validated options Web.Server binds at startup.
#endregion

#region Design
// Every options type validates on start, so a bad configuration fails boot instead of the first
// request. TIP_* environment variables overlay TipOptions after the section bind. CheckoutOptions
// (task 575-008) is the agentic checkout payment rail and session limits. MppDiscoveryOptions
// (task 612) is the x-service-info categories on the OpenAPI document.
// WebBotAuthOptions (task 575-004) validates the Ed25519 key the same way. WebBotAuthKeySource is
// the process-wide key, and TimeProvider is what the signer and the directory use for created.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class WebServerSettings
{
  internal static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection
      .AddFluentValidatedOptions<SampleOptions, SampleOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<SiteMetadata, SiteMetadataValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<WebAuthnOptions, WebAuthnOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<AgentTokenOptions, AgentTokenOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<MeteredCapabilityOptions, MeteredCapabilityOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<TipOptions, TipOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<CheckoutOptions, CheckoutOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<MppDiscoveryOptions, MppDiscoveryOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<AbuseRateLimitOptions, AbuseRateLimitOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection
      .AddFluentValidatedOptions<WebBotAuthOptions, WebBotAuthOptionsValidator>(configuration)
      .ValidateOnStart();

    serviceCollection.AddSingleton<WebBotAuthKeySource>();
    serviceCollection.TryAddSingleton(TimeProvider.System);

    serviceCollection.PostConfigure<TipOptions>(static tipOptions => TipEnvironment.ApplyFromEnvironment(tipOptions));
  }
}
