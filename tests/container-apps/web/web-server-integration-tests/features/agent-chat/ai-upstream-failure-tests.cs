#region Purpose
// Proves how AiUpstreamFailure sorts a provider refusal by status and error body (task 581).
#endregion

#region Design
// Pure: no upstream, no logger. Each row is a status and a body as a provider sends it (xAI's flat
// code and error, an OpenAI-shaped nested error with type and code, HTML, or nothing) and the kind it must map to. The wording per
// kind and key origin is proved through CompleteAsync in ai-chat-telemetry-tests.cs.
#endregion

namespace AiUpstreamFailure_;

internal class AiUpstreamFailure_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AiUpstreamFailure_Given_>();

  [Proves(typeof(AiUpstreamFailure), nameof(AiUpstreamFailure.Classify))]
  [Input(402, "", AiUpstreamFailureKind.CreditsExhausted)]
  [Input(403, """{"code":"permission-denied","error":"Your team has used all available credits."}""", AiUpstreamFailureKind.CreditsExhausted)]
  [Input(429, """{"error":{"code":"billing","message":"Monthly spending limit reached."}}""", AiUpstreamFailureKind.CreditsExhausted)]
  [Input(403, """{"code":"permission-denied","error":"This key cannot use grok-4."}""", AiUpstreamFailureKind.KeyRejected)]
  [Input(403, "<html>Forbidden</html>", AiUpstreamFailureKind.KeyRejected)]
  [Input(401, "", AiUpstreamFailureKind.KeyRejected)]
  [Input(400, """{"code":"invalid-argument","error":"Incorrect API key provided."}""", AiUpstreamFailureKind.KeyRejected)]
  [Input(400, """{"code":"invalid-argument","error":"Unsupported argument."}""", AiUpstreamFailureKind.Unknown)]
  [Input(429, """{"error":{"message":"You exceeded your current quota.","type":"insufficient_quota","code":"insufficient_quota"}}""", AiUpstreamFailureKind.CreditsExhausted)]
  [Input(429, """{"error":{"message":"Quota reached.","type":"insufficient_quota","code":null}}""", AiUpstreamFailureKind.CreditsExhausted)]
  [Input(401, """{"error":{"message":"Incorrect API key provided.","type":"invalid_request_error","code":"invalid_api_key"}}""", AiUpstreamFailureKind.KeyRejected)]
  [Input(429, """{"error":{"message":"Rate limit reached.","type":"requests","code":"rate_limit_exceeded"}}""", AiUpstreamFailureKind.RateLimited)]
  [Input(429, "not json", AiUpstreamFailureKind.RateLimited)]
  [Input(503, """{"error":"credits service down"}""", AiUpstreamFailureKind.Unknown)]
  [Input(500, "", AiUpstreamFailureKind.Unknown)]
  public static async Task StatusAndBody_Should_PickTheKind(int status, string body, AiUpstreamFailureKind expectedAiUpstreamFailureKind)
  {
    AiUpstreamFailure.Classify(status, body).ShouldBe(expectedAiUpstreamFailureKind);
    await Task.CompletedTask;
  }

  [Proves(typeof(AiUpstreamFailure), nameof(AiUpstreamFailure.ToProblem))]
  public static async Task Unknown_Should_BeTheGenericProblem()
  {
    SharedProblemDetails sharedProblemDetails = AiUpstreamFailure.ToProblem(AiUpstreamFailureKind.Unknown, ChatTargetOrigin.User, AiByokMode.Allow);

    sharedProblemDetails.Status.ShouldBe(502);
    sharedProblemDetails.Detail.ShouldBe("The model request failed.");
    await Task.CompletedTask;
  }
}
