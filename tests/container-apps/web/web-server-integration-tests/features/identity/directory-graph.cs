#region Purpose
// Simulate paged Microsoft Graph responses, retries and concurrent directory reads for sync tests.
#endregion

namespace DirectorySyncTests;

internal partial class DirectorySync_Given_
{
  private sealed class Graph : HttpMessageHandler
  {
    internal Guid[] Keys { get; } = Enumerable.Range(0, 9).Select(_ => Guid.NewGuid()).ToArray();
    internal TaskCompletionSource? BothReadingTaskCompletionSource { get; set; }
    private int Waiting;
    internal int Count { get; set; } = 9;
    internal bool Denied { get; set; }
    internal bool Expired { get; set; }
    internal bool FailSecond { get; set; }
    internal int Retries { get; private set; }
    internal string? UserType { get; set; } = "Member";
    internal string Name { get; set; } = "Mira Lane";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
    {
      static Task<HttpResponseMessage> Reply(HttpStatusCode httpStatusCode, object data) =>
        Task.FromResult(new HttpResponseMessage(httpStatusCode) { Content = System.Net.Http.Json.JsonContent.Create(data) });
      if (httpRequestMessage.Method == HttpMethod.Post)
        return Reply(Expired ? HttpStatusCode.Unauthorized : HttpStatusCode.OK, new { access_token = "fake" });

      httpRequestMessage.Headers.Authorization!.Parameter.ShouldBe("fake");
      if (Denied) return Reply(HttpStatusCode.Forbidden, new { });
      if (Retries++ == 0)
      {
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
          Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero) }
        });
      }

      bool second = httpRequestMessage.RequestUri!.Query == "?page=2";
      if (second && FailSecond) return Reply(HttpStatusCode.BadGateway, new { });
      if (!second) httpRequestMessage.RequestUri.Query.ShouldContain("$top=999");
      Dictionary<string, object> page = new()
      {
        ["value"] = Keys.Take(Count).Where((_, index) => (index >= 4) == second).Select(key => new
        {
          id = key, displayName = Name, mail = "mira@example.test", userPrincipalName = "mira@example.test",
          jobTitle = "Engineer", department = "Design", officeLocation = "East", accountEnabled = true,
          assignedLicenses = new[] { new { } }, userType = UserType
        }).ToArray()
      };
      if (!second) page["@odata.nextLink"] = "https://graph.microsoft.com/v1.0/users?page=2";
      if (second && BothReadingTaskCompletionSource is not null) return WaitForBothAsync(page);
      return Reply(HttpStatusCode.OK, page);
    }

    private async Task<HttpResponseMessage> WaitForBothAsync(Dictionary<string, object> page)
    {
      if (Interlocked.Increment(ref Waiting) == 2) BothReadingTaskCompletionSource!.TrySetResult();
      await BothReadingTaskCompletionSource!.Task.WaitAsync(TimeSpan.FromSeconds(30));
      return new HttpResponseMessage(HttpStatusCode.OK) { Content = System.Net.Http.Json.JsonContent.Create(page) };
    }
  }
}
