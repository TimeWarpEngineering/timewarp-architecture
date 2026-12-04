#region Purpose
// Builds the xAI chat client for one API key. Tests replace it so a completion proves which key was used.
#endregion

#region Design
// The upstream caches one client per key and sensitive-telemetry flag up to a bound, and disposes
// a client that leaves the cache once no completion is inside GetResponseAsync. The key is an
// argument and is not logged. The OpenAI client itself is not disposed; the IChatClient pipeline is.
// The pipeline's outer stage is Microsoft.Extensions.AI 11.0.1 OpenTelemetryChatClient. sourceName
// is GenAiTelemetry.SourceName, which that package also uses as the meter name. EnableSensitiveData
// follows the flag passed in, which is XaiChatOptions.EnableSensitiveTelemetry at rent time.
// Instrument: Wraps inner with GenAI OpenTelemetry. Tests pass a stub so a completion does not dial xAI.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public interface IXaiChatClientFactory
{
  IChatClient Create(string apiKey, string endpoint, string model, bool enableSensitiveTelemetry);
}

internal sealed class OpenAiXaiChatClientFactory : IXaiChatClientFactory
{
  private readonly ILoggerFactory LoggerFactory;

  public OpenAiXaiChatClientFactory(ILoggerFactory loggerFactory)
  {
    ArgumentNullException.ThrowIfNull(loggerFactory);
    LoggerFactory = loggerFactory;
  }

  public IChatClient Create(string apiKey, string endpoint, string model, bool enableSensitiveTelemetry)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
    ArgumentException.ThrowIfNullOrWhiteSpace(model);
    OpenAIClient openAIClient = new(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = new Uri(endpoint) });
    return Instrument(openAIClient.GetChatClient(model).AsIChatClient(), LoggerFactory, enableSensitiveTelemetry);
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
        configure: client => client.EnableSensitiveData = enableSensitiveTelemetry
      )
      .Build(services: null);
  }
}
