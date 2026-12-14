#region Purpose
// Adds a provider preset's extra request headers to every OpenAI client call, so chat completions match what the probe sends.
#endregion

#region Design
// The headers come from ChatTargetRequestShape.Headers (ChatTargetProviders.ShapeFor). They are
// fixed preset values and never the key. Set replaces a header the SDK may already have added.
// OpenAiChatClientFactory adds it per call, and only when the shape has headers.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal sealed class ChatTargetRequestHeadersPolicy : System.ClientModel.Primitives.PipelinePolicy
{
  private readonly IReadOnlyList<KeyValuePair<string, string>> Headers;

  public ChatTargetRequestHeadersPolicy(IReadOnlyList<KeyValuePair<string, string>> headers)
  {
    ArgumentNullException.ThrowIfNull(headers);
    Headers = headers;
  }

  public override void Process(
    System.ClientModel.Primitives.PipelineMessage message,
    IReadOnlyList<System.ClientModel.Primitives.PipelinePolicy> pipeline,
    int currentIndex)
  {
    ArgumentNullException.ThrowIfNull(message);
    Apply(message);
    ProcessNext(message, pipeline, currentIndex);
  }

  public override ValueTask ProcessAsync(
    System.ClientModel.Primitives.PipelineMessage message,
    IReadOnlyList<System.ClientModel.Primitives.PipelinePolicy> pipeline,
    int currentIndex)
  {
    ArgumentNullException.ThrowIfNull(message);
    Apply(message);
    return ProcessNextAsync(message, pipeline, currentIndex);
  }

  private void Apply(System.ClientModel.Primitives.PipelineMessage pipelineMessage)
  {
    foreach (KeyValuePair<string, string> headerKeyValuePair in Headers)
    {
      pipelineMessage.Request.Headers.Set(headerKeyValuePair.Key, headerKeyValuePair.Value);
    }
  }
}
