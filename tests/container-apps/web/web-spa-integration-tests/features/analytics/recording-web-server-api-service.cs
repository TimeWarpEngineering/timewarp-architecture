#region Purpose
// Records IWebServerApiService.GetResponse calls so analytics pipeline tests can assert POSTs.
#endregion

#region Design
// In-proc stand-in for the BFF client: no HTTP. Captures every request, optionally throws or
// returns SharedProblemDetails, otherwise a TrackEvent.Response. Singleton on the analytics
// test host; Reset() runs per fact so requests do not leak across tests.
#endregion

namespace TimeWarp.Architecture.Web.Spa.Integration.Tests.Features.Analytics;

using static TimeWarp.Architecture.Features.Analytics.TrackEvent;

internal sealed class RecordingWebServerApiService : IWebServerApiService
{
  public List<IApiRequest> Requests { get; } = [];
  public Exception? ExceptionToThrowException { get; set; }
  public SharedProblemDetails? ProblemToReturnSharedProblemDetails { get; set; }

  public void Reset()
  {
    Requests.Clear();
    ExceptionToThrowException = null;
    ProblemToReturnSharedProblemDetails = null;
  }

  public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
  (
    IApiRequest apiRequest,
    CancellationToken cancellationToken
  ) where TResponse : class
  {
    _ = cancellationToken;
    Requests.Add(apiRequest);

    if (ExceptionToThrowException is not null)
    {
      throw ExceptionToThrowException;
    }

    if (ProblemToReturnSharedProblemDetails is not null)
    {
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(ProblemToReturnSharedProblemDetails);
    }

    if (new Response() is TResponse response)
    {
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response);
    }

    throw new InvalidOperationException($"No canned response for {typeof(TResponse)}.");
  }
}
