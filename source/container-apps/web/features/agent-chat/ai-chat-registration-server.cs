#region Purpose
// Registers the AI chat options and the server upstream. Does not register an unkeyed IChatClient.
#endregion

#region Design
// web-server composes Web.Spa.Program.ConfigureServices, which registers the browser relay as the
// unkeyed IChatClient. Putting the key-bearing client in that slot would let prerender resolve
// it. The handler depends on IAgentChatUpstream instead. Options bind the AI section; a missing
// key leaves ApiKey null and startup succeeds. When AI:ApiKey is set, ValidateOnStart requires
// AI:Endpoint and AI:Model so a partial triplet fails boot instead of pairing the key with xAI
// defaults. The fake flag is not given a default in appsettings.
// The protected-secret store is TryAdd: PostgresDbModule has already registered the EF store when
// a connection string exists. Otherwise the unavailable store stays, and Admin → AI is host-only.
// The chat-client factory is TryAdd so a test can capture the target Ask would send.
// The named outbound HttpClient is SSRF-safe (no redirects, connect-time IP check) and is the
// probe client and the Site/User OpenAI transport. Host completions do not use it. It drops the
// host's resilience and service-discovery handlers (ChatTargetOutbound.Register).
// The probe, the site and user targets, and the resolver are TryAdd. Settings and the current principal are
// optional constructor parameters, so a host that has neither still resolves host-then-site.
// The resolver logger is optional too. A missing logger still treats an unreadable mode as Required.
// Speech-to-text is IAgentSpeechToText over a WebSocket (task 505), not an IChatClient and not an
// HttpClient, so the Aspire standard resilience handler does not wrap it. DictationRelay is scoped:
// it reads the current principal. It shares the options, the admission cap, and the target resolver.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class AiChatRegistration
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(configuration);
    serviceCollection
      .AddOptions<AiChatOptions>()
      .Bind(configuration.GetSection(AiChatOptions.SectionName))
      .ValidateOnStart();
    serviceCollection.AddSingleton<IValidateOptions<AiChatOptions>, AiChatOptionsStartupValidator>();
    serviceCollection.AddSingleton<AgentChatAdmission>();
    serviceCollection.TryAddSingleton<IProtectedSecretStore, UnavailableProtectedSecretStore>();
    serviceCollection.TryAddSingleton<IAiChatClientFactory, OpenAiChatClientFactory>();
    ChatTargetOutbound.Register(serviceCollection);
    serviceCollection.TryAddSingleton<IChatTargetProbe, ChatTargetProbe>();
    serviceCollection.TryAddScoped<ISiteChatTarget, SiteChatTarget>();
    serviceCollection.TryAddScoped<IUserChatTarget, UserChatTarget>();
    serviceCollection.TryAddScoped<IChatTargetResolver, ChatTargetResolver>();
    serviceCollection.AddSingleton<IAgentChatUpstream, AiChatUpstream>();
    serviceCollection.AddSingleton<IAgentSpeechToText, XaiSpeechToText>();
    serviceCollection.TryAddScoped<DictationRelay>();
  }
}
