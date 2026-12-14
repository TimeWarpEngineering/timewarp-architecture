#region Purpose
// Problem details for a user's chat target. Details never include the key.
#endregion

#region Design
// ByokOff is 409: the site mode is Off, so a save would store a target Ask will not use. Rejected
// repeats the field checks. EndpointBlocked is the probe's connect-time refusal. ProviderRejected,
// ProviderRefused, and ProviderUnreachable come from the probe; a provider detail is scrubbed
// before it is built. A provider 4xx is never titled "could not be reached": 401 and 403 are
// ProviderRejected (the key), any other 4xx is ProviderRefused (the request, such as a missing
// header or a key the provider reports as an invalid argument). Unreachable titles are only for
// transport failures, timeouts, and 5xx. The site set uses the same probe problems.
// ListUnreachable: Load models could not reach the host. The form still accepts a typed model id.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class UserChatTargetProblems
{
  public static SharedProblemDetails ByokOff() => new()
  {
    Title = "Bring your own key is off",
    Status = 409,
    Detail = "This site does not accept a personal chat API key."
  };

  public static SharedProblemDetails Rejected(string? endpoint, string? model, string? apiKey) =>
    ChatTargetProblems.Rejected(endpoint, model, apiKey);

  public static SharedProblemDetails EndpointBlocked() => ChatTargetProblems.EndpointBlocked();

  public static SharedProblemDetails ProviderRejected(string detail) => new()
  {
    Title = "The provider rejected the API key",
    Status = 400,
    Detail = detail
  };

  public static SharedProblemDetails ProviderRefused(string detail) => new()
  {
    Title = "The provider refused the request",
    Status = 400,
    Detail = detail
  };

  public static SharedProblemDetails ProviderUnreachable() => new()
  {
    Title = "The provider could not be reached",
    Status = 503,
    Detail = "The provider could not be reached. Nothing was saved."
  };

  public static SharedProblemDetails ListUnreachable() => new()
  {
    Title = "The provider could not be reached",
    Status = 503,
    Detail = ChatTargetModelList.UnreachableMessage
  };
}
