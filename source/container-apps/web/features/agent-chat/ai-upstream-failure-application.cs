#region Purpose
// Turns a failed chat completion (HTTP status and error body) into the problem Ask shows.
#endregion

#region Design
// Task 581, widened for any OpenAI-compatible provider in task 454. A provider answers a failed
// completion with a status and a JSON body. xAI sends {"code":"permission-denied","error":"Your
// team <uuid> has either used all available credits ..."}; OpenAI-shaped APIs send
// {"error":{"message":…,"type":"insufficient_quota","code":"insufficient_quota"}}. Classify reads
// code, error (string or object), error.code, error.message, and error.type for words only; the text
// is never copied into the problem, so the site's team id, a key echoed by the provider, raw
// HTML and internal URLs cannot reach the browser. The detail is always our own sentence from
// AiByokCopy, so there is no provider text to scrub.
// Billing wins first: 402, or a 403 or 429 whose text mentions credits, a spending limit, or
// insufficient_quota. Then 401, any other 403, and a 400 whose message names the API key are a rejected key.
// Then 429 is a rate limit. Everything else, including 5xx and a body that is not JSON, is
// Unknown and keeps the generic AgentChatProblems.UpstreamFailed.
// The wording depends on whose key the turn used: User is the person's own BYOK key. Site, Host
// and None (no resolver) are the site's key, so the copy says "the site's" and never "your team".
// ToProblem: one problem per kind; Unknown is the generic 502.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public enum AiUpstreamFailureKind
{
  Unknown = 0,

  CreditsExhausted = 1,

  KeyRejected = 2,

  RateLimited = 3
}

public static class AiUpstreamFailure
{
  public static AiUpstreamFailureKind Classify(int status, string? body)
  {
    string message = ErrorText(body);
    bool billing = message.Contains("credit", StringComparison.OrdinalIgnoreCase)
      || message.Contains("spending limit", StringComparison.OrdinalIgnoreCase)
      || message.Contains("insufficient_quota", StringComparison.OrdinalIgnoreCase);
    if (status == 402 || (billing && status is 403 or 429))
    {
      return AiUpstreamFailureKind.CreditsExhausted;
    }

    if (status is 401 or 403)
    {
      return AiUpstreamFailureKind.KeyRejected;
    }

    if (status == 400 && message.Contains("api key", StringComparison.OrdinalIgnoreCase))
    {
      return AiUpstreamFailureKind.KeyRejected;
    }

    return status == 429 ? AiUpstreamFailureKind.RateLimited : AiUpstreamFailureKind.Unknown;
  }

  public static SharedProblemDetails ToProblem
  (
    AiUpstreamFailureKind aiUpstreamFailureKind,
    ChatTargetOrigin chatTargetOrigin,
    AiByokMode aiByokMode
  ) =>
    aiUpstreamFailureKind switch
    {
      AiUpstreamFailureKind.CreditsExhausted =>
        AgentChatProblems.UpstreamCreditsExhausted(AiByokCopy.CreditsExhaustedDetail(chatTargetOrigin, aiByokMode)),
      AiUpstreamFailureKind.KeyRejected =>
        AgentChatProblems.UpstreamKeyRejected(AiByokCopy.KeyRejectedDetail(chatTargetOrigin, aiByokMode)),
      AiUpstreamFailureKind.RateLimited =>
        AgentChatProblems.UpstreamRateLimited(AiByokCopy.RateLimitedDetail(chatTargetOrigin)),
      _ => AgentChatProblems.UpstreamFailed()
    };

  public static SharedProblemDetails ToProblem
  (
    int status,
    string? body,
    ChatTargetOrigin chatTargetOrigin,
    AiByokMode aiByokMode
  ) =>
    ToProblem(Classify(status, body), chatTargetOrigin, aiByokMode);

  private static string ErrorText(string? body)
  {
    if (string.IsNullOrWhiteSpace(body))
    {
      return "";
    }

    try
    {
      using var jsonDocument = JsonDocument.Parse(body);
      if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
      {
        return "";
      }

      var stringBuilder = new StringBuilder();
      AppendText(stringBuilder, jsonDocument.RootElement, "code");
      AppendText(stringBuilder, jsonDocument.RootElement, "error");
      if (jsonDocument.RootElement.TryGetProperty("error", out JsonElement errorJsonElement)
        && errorJsonElement.ValueKind == JsonValueKind.Object)
      {
        AppendText(stringBuilder, errorJsonElement, "code");
        AppendText(stringBuilder, errorJsonElement, "message");
        AppendText(stringBuilder, errorJsonElement, "type");
      }

      return stringBuilder.ToString();
    }
    catch (JsonException)
    {
      return "";
    }
  }

  private static void AppendText(StringBuilder stringBuilder, JsonElement jsonElement, string propertyName)
  {
    if (jsonElement.TryGetProperty(propertyName, out JsonElement propertyJsonElement)
      && propertyJsonElement.ValueKind == JsonValueKind.String)
    {
      stringBuilder.Append(propertyJsonElement.GetString());
      stringBuilder.Append(' ');
    }
  }
}
