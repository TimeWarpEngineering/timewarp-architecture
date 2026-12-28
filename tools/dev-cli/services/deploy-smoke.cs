#region Purpose
// HTTP smoke of a deployed ingress: the two anonymous paths, with a cold-start budget.
#endregion

#region Design
// Task 393. The paths and the retry rule live in DeployPipeline so tests can lock them without
// a network. This file only performs the GETs. A transport failure or an HTTP 5xx is retried
// until SmokeBudget; a 4xx stops. /api/health is not requested: that check opens Postgres and
// would keep Neon compute awake. Response bodies are not printed.
#endregion

namespace DevCli.Services;

internal sealed record DeploySmokeResult(bool Ok, IReadOnlyList<string> Lines, IReadOnlyList<string> AttemptedPaths)
{
  internal static DeploySmokeResult BeforeRequest() => new(false, [], []);
}

internal static class DeploySmoke
{
  internal static async Task<DeploySmokeResult> CheckAsync(string baseUrl, IReadOnlyList<string> paths, CancellationToken cancellationToken)
  {
    using HttpClient httpClient = new() { Timeout = DeployPipeline.SmokeAttemptTimeout };
    DateTime deadline = DateTime.UtcNow + DeployPipeline.SmokeBudget;
    List<string> lines = [];
    List<string> attemptedPaths = [];
    foreach (string path in paths)
    {
      string url = DeployPipeline.SmokeUrl(baseUrl, path);
      attemptedPaths.Add(path);
      while (true)
      {
        cancellationToken.ThrowIfCancellationRequested();
        (int? status, string? error) = await GetAsync(httpClient, url, cancellationToken);
        if (status is >= 200 and <= 299)
        {
          lines.Add($"{status} {path}");
          break;
        }

        if (!DeployPipeline.ShouldRetrySmoke(status) || DateTime.UtcNow >= deadline)
        {
          string detail = status is null ? error ?? "no response" : $"HTTP {status}";
          lines.Add($"failed {path} ({detail})");
          return new DeploySmokeResult(false, lines, attemptedPaths);
        }

        await Task.Delay(DeployPipeline.SmokeDelay, cancellationToken);
      }
    }

    return new DeploySmokeResult(true, lines, attemptedPaths);
  }

  private static async Task<(int? Status, string? Error)> GetAsync(HttpClient httpClient, string url, CancellationToken cancellationToken)
  {
    try
    {
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(new Uri(url), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
      return ((int)httpResponseMessage.StatusCode, null);
    }
    catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
    {
      return (null, exception.Message);
    }
  }
}
