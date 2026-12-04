#region Purpose
// Registers the xAI chat options and the server upstream. Does not register an unkeyed IChatClient.
#endregion

#region Design
// web-server composes Web.Spa.Program.ConfigureServices, which registers the browser relay as the
// unkeyed IChatClient. Putting the key-bearing client in that slot would let prerender resolve
// it. The handler depends on IAgentChatUpstream instead. Options bind the XAI section; a missing
// key leaves ApiKey null and startup succeeds. The fake flag is not given a default in appsettings.
// The protected-secret store is TryAdd: PostgresDbModule has already registered the EF store when
// a connection string exists. Otherwise the unavailable store stays, and Admin → AI is host-only.
// The chat-client factory is TryAdd so a test can capture the key Ask would send.
// The probe, the user key, and the resolver are TryAdd. Settings and the current principal are
// optional constructor parameters, so a host that has neither still resolves host-then-site.
// The resolver logger is optional too. A missing logger still treats an unreadable mode as Required.
// Speech-to-text is IAgentSpeechToText over a WebSocket (task 505), not an IChatClient and not an
// HttpClient, so the Aspire standard resilience handler does not wrap it. DictationRelay is scoped:
// it reads the current principal. It shares the options, the admission cap, and the key resolver.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class XaiChatRegistration
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(configuration);
    serviceCollection
      .AddOptions<XaiChatOptions>()
      .Bind(configuration.GetSection(XaiChatOptions.SectionName));
    serviceCollection.AddSingleton<AgentChatAdmission>();
    serviceCollection.TryAddSingleton<IProtectedSecretStore, UnavailableProtectedSecretStore>();
    serviceCollection.TryAddSingleton<IXaiChatClientFactory, OpenAiXaiChatClientFactory>();
    serviceCollection.AddHttpClient(XaiApiKeyProbe.HttpClientName);
    serviceCollection.TryAddSingleton<IXaiApiKeyProbe, XaiApiKeyProbe>();
    serviceCollection.TryAddScoped<ISiteXaiApiKey, SiteXaiApiKey>();
    serviceCollection.TryAddScoped<IUserXaiApiKey, UserXaiApiKey>();
    serviceCollection.TryAddScoped<IXaiApiKeyResolver, XaiApiKeyResolver>();
    serviceCollection.AddSingleton<IAgentChatUpstream, XaiChatUpstream>();
    serviceCollection.AddSingleton<IAgentSpeechToText, XaiSpeechToText>();
    serviceCollection.TryAddScoped<DictationRelay>();
  }
}
