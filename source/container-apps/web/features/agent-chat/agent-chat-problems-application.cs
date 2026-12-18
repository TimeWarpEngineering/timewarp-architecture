#region Purpose
// Problem details for the chat relay. Details are safe to show; they never include upstream exceptions.
#endregion

#region Design
// Unauthenticated is defense in depth behind EndpointAuthorize. NotConfigured is a 503 so the
// client can show the environment's setup hint without treating a missing key as a crash. TooManyRequests
// is the admission cap. UpstreamFailed stays generic because provider exceptions can echo the key.
// The Upstream* problems (task 581) carry a detail from AiByokCopy, never provider text. They are
// 502 or 429, never 401 or 403, so the browser does not read a rejected API key as its own sign-in
// or permission failing.
// SystemRoleNotAccepted (task 620) is the 400 for a client system message on a scoped turn
// (AnswerScope); the detail is our own copy.
// AssistantOff (task 635) is the refusal while an administrator has turned the assistant off
// (SiteSettings.AssistantEnabled false). It is a 409 with its own Type, AssistantOffProblemType, so
// a client tells it from a missing key (503 NotConfigured) and does not offer setup steps: the
// site chose not to offer Ask. It is not 401 or 403, which the browser reads as its own sign-in or
// permission failing.
// NotConfigured: 503 whose detail names the key the current policy still needs. The detail must not contain a key.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class AgentChatProblems
{
  public static SharedProblemDetails AssistantOff() => new()
  {
    Type = AiChatDefaults.AssistantOffProblemType,
    Title = "Assistant turned off",
    Status = 409,
    Detail = "The assistant is turned off on this site."
  };

  public static SharedProblemDetails Unauthenticated() => new()
  {
    Title = "Unauthenticated",
    Status = 401,
    Detail = "No authenticated principal."
  };

  public static SharedProblemDetails NotConfigured(bool development) =>
    NotConfigured(AiChatDefaults.HostSetupText(development));

  public static SharedProblemDetails NotConfigured(string detail) => new()
  {
    Title = "AI not configured",
    Status = 503,
    Detail = detail
  };

  public static SharedProblemDetails TooManyRequests() => new()
  {
    Title = "Too many requests",
    Status = 429,
    Detail = "Too many model requests. Wait a moment and try again."
  };

  public static SharedProblemDetails UpstreamFailed() => new()
  {
    Title = "Model request failed",
    Status = 502,
    Detail = "The model request failed."
  };

  public static SharedProblemDetails UpstreamCreditsExhausted(string detail) => new()
  {
    Title = "AI credits exhausted",
    Status = 502,
    Detail = detail
  };

  public static SharedProblemDetails UpstreamKeyRejected(string detail) => new()
  {
    Title = "AI key rejected",
    Status = 502,
    Detail = detail
  };

  public static SharedProblemDetails UpstreamRateLimited(string detail) => new()
  {
    Title = "AI rate limited",
    Status = 429,
    Detail = detail
  };

  public static SharedProblemDetails SystemRoleNotAccepted() => new()
  {
    Title = "System messages not accepted",
    Status = 400,
    Detail = "This assistant runs on the site's key, so it does not accept system messages. Send the request as a user message."
  };

  public static SharedProblemDetails EmptyModelResponse() => new()
  {
    Title = "Empty model response",
    Status = 502,
    Detail = "The model returned an empty response."
  };
}
