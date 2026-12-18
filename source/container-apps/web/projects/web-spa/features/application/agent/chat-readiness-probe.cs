#region Purpose
// Maps the Ask configuration probe's outcome (response, problem, or file) to a readiness result.
#endregion

#region Design
// Task 293. One pure function per outcome so the mapping is unit-tested without a store or HTTP.
// Only a 200 whose Configured is false is NotConfigured. 401 is Unauthenticated: the endpoint
// requires the identity-session cookie and the user is signed out (or the session expired). Every
// other problem, including 403, 5xx, the transport's synthetic 499 for a cancelled request, and an
// unexpected file body, is Error with the text from Describe so the user sees what failed.
// Describe is shared with RelayChatClient so a failed completion reads the same way.
// Task 635: a problem whose Type is AiChatDefaults.AssistantOffProblemType is Off, not Error:
// the administrator turned the assistant off, so there is nothing to retry or set up. CanSetUp is
// the response's CanSetUp, false for every problem.
// FromFileResponse: The endpoint never returns a file; treat one as a failed probe.
// Describe: "401 Unauthorized: detail" style text for a problem. Never empty.
// TurnErrorText (task 581): the sentence the Ask error banner shows for a failed turn. A relay
// problem's Detail is our own prose (the provider credits, key, or rate-limit sentence), so the banner
// shows it without the "502 Title:" prefix Describe adds for diagnostics. UserText picks the
// detail and falls back to Describe when the detail is empty. TurnErrorText shows an exception's
// message and falls back to TurnErrorFallback when it has none.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed record ChatProbeResult
(
  CatalogAgentReadiness CatalogAgentReadiness,
  string SetupCommand,
  string? Model,
  string? Problem,
  string? AdminHint = null,
  string? KeyHint = null,
  string? Endpoint = null,
  bool ManagedByHost = false,
  bool CanSetUp = false
);

public static class ChatReadinessProbe
{
  public const int UnauthorizedStatus = 401;

  public static ChatProbeResult FromResponse(GetAgentChatConfiguration.Response response)
  {
    ArgumentNullException.ThrowIfNull(response);
    return new ChatProbeResult
    (
      response.Configured ? CatalogAgentReadiness.Configured : CatalogAgentReadiness.NotConfigured,
      string.IsNullOrWhiteSpace(response.SetupCommand) ? AiChatDefaults.DeployedSetupHint : response.SetupCommand,
      response.Configured ? response.Model : null,
      null,
      string.IsNullOrWhiteSpace(response.AdminHint) ? null : response.AdminHint.Trim(),
      string.IsNullOrWhiteSpace(response.KeyHint) ? null : response.KeyHint.Trim(),
      response.Configured ? response.Endpoint : null,
      response.Configured && response.ManagedByHost,
      response.CanSetUp
    );
  }

  public static ChatProbeResult FromProblem(SharedProblemDetails sharedProblemDetails)
  {
    ArgumentNullException.ThrowIfNull(sharedProblemDetails);
    if (string.Equals(sharedProblemDetails.Type, AiChatDefaults.AssistantOffProblemType, StringComparison.Ordinal))
    {
      return new ChatProbeResult(CatalogAgentReadiness.Off, AiChatDefaults.DeployedSetupHint, null, null);
    }

    return sharedProblemDetails.Status == UnauthorizedStatus
      ? new ChatProbeResult(CatalogAgentReadiness.Unauthenticated, AiChatDefaults.DeployedSetupHint, null, null)
      : new ChatProbeResult(CatalogAgentReadiness.Error, AiChatDefaults.DeployedSetupHint, null, Describe(sharedProblemDetails));
  }

  public static ChatProbeResult FromFileResponse() =>
    new
    (
      CatalogAgentReadiness.Error,
      AiChatDefaults.DeployedSetupHint,
      null,
      "The server returned a file instead of the assistant configuration."
    );

  public static string Describe(SharedProblemDetails sharedProblemDetails)
  {
    ArgumentNullException.ThrowIfNull(sharedProblemDetails);
    string status = sharedProblemDetails.Status is { } code ? code.ToString(System.Globalization.CultureInfo.InvariantCulture) : "No status";
    string title = string.IsNullOrWhiteSpace(sharedProblemDetails.Title) ? "Request failed" : sharedProblemDetails.Title.Trim();
    string head = $"{status} {title}";
    return string.IsNullOrWhiteSpace(sharedProblemDetails.Detail) || string.Equals(sharedProblemDetails.Detail.Trim(), title, StringComparison.Ordinal)
      ? head
      : $"{head}: {sharedProblemDetails.Detail.Trim()}";
  }

  public const string TurnErrorFallback = "Something went wrong. Please try again.";

  public static string UserText(SharedProblemDetails sharedProblemDetails)
  {
    ArgumentNullException.ThrowIfNull(sharedProblemDetails);
    return string.IsNullOrWhiteSpace(sharedProblemDetails.Detail)
      ? Describe(sharedProblemDetails)
      : sharedProblemDetails.Detail.Trim();
  }

  public static string TurnErrorText(Exception? exception) =>
    string.IsNullOrWhiteSpace(exception?.Message) ? TurnErrorFallback : exception.Message.Trim();
}
