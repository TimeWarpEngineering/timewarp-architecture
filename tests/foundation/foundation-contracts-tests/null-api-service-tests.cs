#region Purpose
// Verifies NullApiService returns a 501 problem arm and never throws for missing transport.
#endregion

namespace TimeWarp.Architecture.Foundation.Contracts.Tests;

internal class NullApiService_GetResponse
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<NullApiService_GetResponse>();

  private sealed class SampleRequest : IApiRequest
  {
    public string GetRoute() => "/api/sample";
    public HttpVerb GetHttpVerb() => HttpVerb.Get;
  }

  private sealed class ThrowingRouteRequest : IApiRequest
  {
    public string GetRoute() => throw new InvalidOperationException("route broken");
    public HttpVerb GetHttpVerb() => HttpVerb.Post;
  }

  public static async Task Returns_problem_arm_with_501_and_does_not_throw()
  {
    NullApiService nullApiService = new();
    SampleRequest sampleRequest = new();

    OneOf<object, FileResponse, SharedProblemDetails> result =
      await nullApiService.GetResponse<object>(sampleRequest, CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT2;
    sharedProblemDetails.Status.ShouldBe((int)HttpStatusCode.NotImplemented);
    sharedProblemDetails.Title.ShouldBe("No API backend");
    sharedProblemDetails.Detail.ShouldNotBeNull();
    sharedProblemDetails.Detail.ShouldContain(typeof(SampleRequest).FullName!);
    sharedProblemDetails.Detail.ShouldContain("Get");
    sharedProblemDetails.Detail.ShouldContain("/api/sample");
  }

  public static async Task Returns_problem_arm_when_route_metadata_throws()
  {
    NullApiService nullApiService = new();
    ThrowingRouteRequest throwingRouteRequest = new();

    OneOf<object, FileResponse, SharedProblemDetails> result =
      await nullApiService.GetResponse<object>(throwingRouteRequest, CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT2;
    sharedProblemDetails.Status.ShouldBe((int)HttpStatusCode.NotImplemented);
    sharedProblemDetails.Detail.ShouldNotBeNull();
    sharedProblemDetails.Detail!.ShouldContain(typeof(ThrowingRouteRequest).FullName!);
    sharedProblemDetails.Detail.ShouldContain("route unavailable");
  }
}
