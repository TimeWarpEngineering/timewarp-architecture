#region Purpose
// Thrown by AgentIdentityClient when an agent ceremony request does not succeed.
#endregion

#region Design
// Carries the HTTP status and the raw response body (problem details) so the caller sees the
// server's own reason; the client does not parse or hide it. StatusCode is null when the failure
// was an unreadable success body rather than an error status. The three standard constructors
// exist for CA1032.
#endregion

namespace TimeWarp.Identity;

public sealed class AgentIdentityRequestException : Exception
{
  public AgentIdentityRequestException()
  {
  }

  public AgentIdentityRequestException(string message) : base(message)
  {
  }

  public AgentIdentityRequestException(string message, Exception innerException) : base(message, innerException)
  {
  }

  public AgentIdentityRequestException(string route, int? statusCode, string responseBody)
    : base(BuildMessage(route, statusCode, responseBody))
  {
    Route = route;
    StatusCode = statusCode;
    ResponseBody = responseBody;
  }

  public string? Route { get; }

  public int? StatusCode { get; }

  public string? ResponseBody { get; }

  private static string BuildMessage(string route, int? statusCode, string responseBody) =>
    statusCode is null
      ? $"POST {route} returned an unreadable success body: {responseBody}"
      : $"POST {route} returned HTTP {statusCode}: {responseBody}";
}
