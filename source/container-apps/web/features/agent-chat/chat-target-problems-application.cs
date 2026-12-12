#region Purpose
// Problem details for admin writes of the site chat target. Details never include the key.
#endregion

#region Design
// HostManaged is 409: the host value wins and the stored row must not change. StorageUnavailable
// is 503 when this host has no durable store. Its detail is the host setup text and does not say
// to open Admin → AI. StorageFailed is 503 when the store throws (missing table or the database
// is down), matching site settings. Rejected repeats the contract validator's field checks, so a
// caller that skips the mediator still cannot store a target the validator would refuse. Its
// detail names each failing field's rule and never the submitted value. EndpointBlocked is the
// connect-time refusal for a private or otherwise blocked address; it uses one fixed sentence.
// HostManaged: The host chat-target triplet is set. Admin cannot change the stored target.
// ApiKeyRequired: Load models with no pasted key and no stored key for this endpoint.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class ChatTargetProblems
{
  public static SharedProblemDetails Unauthenticated() => new()
  {
    Title = "Unauthenticated",
    Status = 401,
    Detail = "No authenticated principal."
  };

  public static SharedProblemDetails HostManaged() => new()
  {
    Title = "Managed by the host",
    Status = 409,
    Detail = "The deployment chat target is set. Admin cannot change it."
  };

  public static SharedProblemDetails StorageUnavailable(bool development) => new()
  {
    Title = "Host configuration only",
    Status = 503,
    Detail = AiChatDefaults.HostSetupText(development)
  };

  public static SharedProblemDetails StorageFailed() => new()
  {
    Title = "Chat target storage unavailable",
    Status = 503,
    Detail = "Protected secret storage is unavailable. Retry after database migrations finish."
  };

  public static SharedProblemDetails Rejected(string? endpoint, string? model, string? apiKey) => new()
  {
    Title = "Invalid chat target",
    Status = 400,
    Detail = RejectedDetail(endpoint, model, apiKey)
  };

  public static SharedProblemDetails EndpointBlocked() => new()
  {
    Title = "Invalid chat target",
    Status = 400,
    Detail = ChatTargetOutboundAddress.BlockedMessage
  };

  public static SharedProblemDetails ApiKeyRequired() => new()
  {
    Title = "API key required",
    Status = 400,
    Detail = ChatTargetModelList.ApiKeyRequiredMessage
  };

  internal static string RejectedDetail(string? endpoint, string? model, string? apiKey)
  {
    List<string> sentences = [];
    if (!ChatTargetFields.IsAcceptableEndpoint(endpoint))
    {
      sentences.Add(ChatTargetFields.EndpointMessage);
    }

    if (!ChatTargetFields.IsAcceptableModel(model))
    {
      sentences.Add(ChatTargetFields.ModelMessage);
    }

    if (!ChatTargetFields.IsAcceptableApiKey(apiKey))
    {
      sentences.Add(ChatTargetFields.ApiKeyMessage);
    }

    return string.Join(" ", sentences);
  }
}
