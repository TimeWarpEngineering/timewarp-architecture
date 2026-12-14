#region Purpose
// User-facing sentences when the provider's model list cannot fill the model picker.
#endregion

#region Design
// Shared by the probe, the list contracts' mock factories, and the SPA. None of the sentences
// include an API key or a host name. Unreachable is only for a transport failure, a timeout, or a
// 5xx; a provider 4xx shows the provider's scrubbed message instead. ApiKeyRequiredMessage: Used when no pasted key is present
// and the stored key must not be sent to this endpoint.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class ChatTargetModelListCopy
{
  public const string NotSupported = "This endpoint does not list models. Enter a model id.";

  public const string Malformed = "The provider did not return a model list. Enter a model id.";

  public const string Unreachable = "The provider could not be reached. Enter a model id.";

  public const string ApiKeyRequired = "Paste the API key for this endpoint.";
}
