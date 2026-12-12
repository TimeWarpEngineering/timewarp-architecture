#region Purpose
// Parsed GET {endpoint}/models result: sorted unique ids, or a message when the list cannot be used.
#endregion

#region Design
// Loaded with an empty list is a real empty catalog, not a parse failure. NotSupported and
// Malformed stay a success for the UI so a person can still type a model id. Messages never
// include an API key. Loaded: 2xx body with a data array. NotSupported: 404 or 501.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public sealed class ChatTargetModelList
{
  public const string NotSupportedMessage = ChatTargetModelListCopy.NotSupported;

  public const string MalformedMessage = ChatTargetModelListCopy.Malformed;

  public const string UnreachableMessage = ChatTargetModelListCopy.Unreachable;

  public const string ApiKeyRequiredMessage = ChatTargetModelListCopy.ApiKeyRequired;

  private ChatTargetModelList(IReadOnlyList<string> models, string? message)
  {
    Models = models;
    Message = message;
  }

  public IReadOnlyList<string> Models { get; }

  public string? Message { get; }

  public static ChatTargetModelList Loaded(IReadOnlyList<string> models)
  {
    ArgumentNullException.ThrowIfNull(models);
    return new(models, null);
  }

  public static ChatTargetModelList NotSupported() => new([], NotSupportedMessage);

  public static ChatTargetModelList Malformed() => new([], MalformedMessage);
}
