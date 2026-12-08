#region Purpose
// Proves how XaiUpstreamFailure sorts an xAI refusal by status and error body (task 581).
#endregion

#region Design
// Pure: no upstream, no logger. Each row is a status and a body as xAI sends it (flat code and
// error, a nested error object, HTML, or nothing) and the kind it must map to. The wording per
// kind and key origin is proved through CompleteAsync in xai-chat-telemetry-tests.cs.
#endregion

namespace XaiUpstreamFailure_;

internal class XaiUpstreamFailure_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<XaiUpstreamFailure_Given_>();

  [Proves(typeof(XaiUpstreamFailure), nameof(XaiUpstreamFailure.Classify))]
  [Input(402, "", XaiUpstreamFailureKind.CreditsExhausted)]
  [Input(403, """{"code":"permission-denied","error":"Your team has used all available credits."}""", XaiUpstreamFailureKind.CreditsExhausted)]
  [Input(429, """{"error":{"code":"billing","message":"Monthly spending limit reached."}}""", XaiUpstreamFailureKind.CreditsExhausted)]
  [Input(403, """{"code":"permission-denied","error":"This key cannot use grok-4."}""", XaiUpstreamFailureKind.KeyRejected)]
  [Input(403, "<html>Forbidden</html>", XaiUpstreamFailureKind.KeyRejected)]
  [Input(401, "", XaiUpstreamFailureKind.KeyRejected)]
  [Input(400, """{"code":"invalid-argument","error":"Incorrect API key provided."}""", XaiUpstreamFailureKind.KeyRejected)]
  [Input(400, """{"code":"invalid-argument","error":"Unsupported argument."}""", XaiUpstreamFailureKind.Unknown)]
  [Input(429, "not json", XaiUpstreamFailureKind.RateLimited)]
  [Input(503, """{"error":"credits service down"}""", XaiUpstreamFailureKind.Unknown)]
  [Input(500, "", XaiUpstreamFailureKind.Unknown)]
  public static async Task StatusAndBody_Should_PickTheKind(int status, string body, XaiUpstreamFailureKind expectedXaiUpstreamFailureKind)
  {
    XaiUpstreamFailure.Classify(status, body).ShouldBe(expectedXaiUpstreamFailureKind);
    await Task.CompletedTask;
  }

  [Proves(typeof(XaiUpstreamFailure), nameof(XaiUpstreamFailure.ToProblem))]
  public static async Task Unknown_Should_BeTheGenericProblem()
  {
    SharedProblemDetails sharedProblemDetails = XaiUpstreamFailure.ToProblem(XaiUpstreamFailureKind.Unknown, XaiApiKeyOrigin.User, XaiByokMode.Allow);

    sharedProblemDetails.Status.ShouldBe(502);
    sharedProblemDetails.Detail.ShouldBe("The model request failed.");
    await Task.CompletedTask;
  }
}
