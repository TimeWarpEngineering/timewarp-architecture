#region Purpose
// Checks a chat target's endpoint and API key with a cheap call before the target is stored, and lists the provider's models.
#endregion

#region Design
// A failure does not save. The problem detail is safe to show: it never contains the key.
// The server implementation uses the provider preset's ChatTargetRequestShape (headers, validate
// path, list paging). Tests substitute this port. ListModelsAsync parses the OpenAI data[].id list. Fakes that only implement ValidateAsync
// get an empty list when the key is accepted. ValidateAsync: True when the provider accepted
// the key. A problem means do not store it. ListModelsAsync: Sorted unique ids, or a problem.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public interface IChatTargetProbe
{
  Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(string endpoint, string apiKey, CancellationToken cancellationToken);

  Task<OneOf<ChatTargetModelList, SharedProblemDetails>> ListModelsAsync(
    string endpoint,
    string apiKey,
    CancellationToken cancellationToken)
  {
    return ListFromValidateAsync(this, endpoint, apiKey, cancellationToken);
  }

  private static async Task<OneOf<ChatTargetModelList, SharedProblemDetails>> ListFromValidateAsync(
    IChatTargetProbe chatTargetProbe,
    string endpoint,
    string apiKey,
    CancellationToken cancellationToken)
  {
    OneOf<bool, SharedProblemDetails> validated = await chatTargetProbe
      .ValidateAsync(endpoint, apiKey, cancellationToken)
      .ConfigureAwait(false);
    if (validated.TryPickT1(out SharedProblemDetails sharedProblemDetails, out bool accepted))
    {
      return sharedProblemDetails;
    }

    return accepted
      ? ChatTargetModelList.Loaded([])
      : UserChatTargetProblems.ListUnreachable();
  }
}
