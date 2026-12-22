#region Purpose
// Builds the OpenAI-compatible chat client for one chat target. Tests replace it so a completion proves which target was used.
#endregion

#region Design
// The client is OpenAIClient with ApiKeyCredential (Authorization: Bearer) and
// OpenAIClientOptions.Endpoint, then GetChatClient(model).AsIChatClient(): chat completions only,
// no Azure api-key header and no api-version query. The upstream caches one client per endpoint,
// model, key, sensitive-telemetry flag, and origin up to a bound, and disposes
// a client that leaves the cache once no completion is inside GetResponseAsync. The key is an
// argument and is not logged. The OpenAI client itself is not disposed; the IChatClient pipeline is.
// The pipeline's outer stage is Microsoft.Extensions.AI 11.0.1 OpenTelemetryChatClient. sourceName
// is GenAiTelemetry.SourceName, which that package also uses as the meter name. EnableSensitiveData
// follows the flag passed in, which is AiChatOptions.EnableSensitiveTelemetry at rent time.
// Site and User set OpenAIClientOptions.Transport to the SSRF-safe named HttpClient. Host leaves
// Transport unset so operator-trusted AI:Endpoint may be http or local.
// Every origin adds the endpoint's preset headers (ChatTargetProviders.ShapeFor, for example
// Anthropic's anthropic-version) through ChatTargetRequestHeadersPolicy, so a chat completion sends
// what the save-time probe sent. Anthropic's /v1/chat/completions accepted Bearer alone on
// 2026-12-14; the header is its documented version pin and changes nothing else.
// Instrument: Wraps inner with GenAI OpenTelemetry. Tests pass a stub so a completion does not dial the provider.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public interface IAiChatClientFactory
{
  IChatClient Create(
    string apiKey,
    string endpoint,
    string model,
    bool enableSensitiveTelemetry,
    ChatTargetOrigin chatTargetOrigin);
}

internal sealed class OpenAiChatClientFactory : IAiChatClientFactory
{
  private readonly ILoggerFactory LoggerFactory;

  private readonly IHttpClientFactory HttpClientFactory;

  public OpenAiChatClientFactory(ILoggerFactory loggerFactory, IHttpClientFactory httpClientFactory)
  {
    ArgumentNullException.ThrowIfNull(loggerFactory);
    ArgumentNullException.ThrowIfNull(httpClientFactory);
    LoggerFactory = loggerFactory;
    HttpClientFactory = httpClientFactory;
  }

  public IChatClient Create(
    string apiKey,
    string endpoint,
    string model,
    bool enableSensitiveTelemetry,
    ChatTargetOrigin chatTargetOrigin)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
    ArgumentException.ThrowIfNullOrWhiteSpace(model);
    OpenAIClient openAIClient = new(
      new ApiKeyCredential(apiKey),
      CreateClientOptions(endpoint, chatTargetOrigin, HttpClientFactory));
    return Instrument(openAIClient.GetChatClient(model).AsIChatClient(), LoggerFactory, enableSensitiveTelemetry);
  }

  internal static OpenAIClientOptions CreateClientOptions(
    string endpoint,
    ChatTargetOrigin chatTargetOrigin,
    IHttpClientFactory httpClientFactory)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
    ArgumentNullException.ThrowIfNull(httpClientFactory);
    OpenAIClientOptions openAIClientOptions = new() { Endpoint = new Uri(endpoint) };
    if (chatTargetOrigin is ChatTargetOrigin.Site or ChatTargetOrigin.User)
    {
      HttpClient httpClient = httpClientFactory.CreateClient(ChatTargetOutbound.HttpClientName);
      openAIClientOptions.Transport = new System.ClientModel.Primitives.HttpClientPipelineTransport(httpClient);
    }

    ChatTargetRequestShape chatTargetRequestShape = ChatTargetProviders.ShapeFor(endpoint);
    if (chatTargetRequestShape.Headers.Count > 0)
    {
      openAIClientOptions.AddPolicy(
        new ChatTargetRequestHeadersPolicy(chatTargetRequestShape.Headers),
        System.ClientModel.Primitives.PipelinePosition.PerCall);
    }

    return openAIClientOptions;
  }

  internal static IChatClient Instrument(
    IChatClient innerChatClient,
    ILoggerFactory loggerFactory,
    bool enableSensitiveTelemetry)
  {
    ArgumentNullException.ThrowIfNull(innerChatClient);
    ArgumentNullException.ThrowIfNull(loggerFactory);
    return innerChatClient
      .AsBuilder()
      .UseOpenTelemetry
      (
        loggerFactory,
        sourceName: GenAiTelemetry.SourceName,
        configure: openTelemetryChatClient => openTelemetryChatClient.EnableSensitiveData = enableSensitiveTelemetry
      )
      .Build(services: null);
  }
}
