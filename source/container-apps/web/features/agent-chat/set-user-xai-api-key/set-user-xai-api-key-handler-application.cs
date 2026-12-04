#region Purpose
// Stores a new xAI API key for the signed-in user. The response is the status, not the key.
#endregion

#region Design
// Validation has already rejected an empty or short key. The service trims, refuses Off, and
// calls xAI before it writes. A probe problem is returned unchanged and does not contain the
// submitted value. The audit line is written in the service.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.SetUserXaiApiKey;

public sealed class SetUserXaiApiKey
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IUserXaiApiKey KeysUserXaiApiKey;

    public Handler(ICurrentPrincipalAccessor currentPrincipalAccessor, IUserXaiApiKey userXaiApiKey)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysUserXaiApiKey = userXaiApiKey;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command request,
      CancellationToken cancellationToken)
    {
      PrincipalId? principalId = await CurrentPrincipalAccessor
        .GetCurrentPrincipalIdAsync(cancellationToken)
        .ConfigureAwait(false);
      if (principalId is null)
      {
        return XaiApiKeyProblems.Unauthenticated();
      }

      OneOf<UserXaiApiKeyStatus, SharedProblemDetails> result = await KeysUserXaiApiKey
        .SetAsync(principalId.Value.Value, request.ApiKey, cancellationToken)
        .ConfigureAwait(false);
      return result.Match<OneOf<Response, SharedProblemDetails>>(
        status => Copy(GetUserXaiApiKeyStatus.ToResponse(status)),
        problem => problem);
    }

    private static Response Copy(TimeWarp.Architecture.Features.AgentChats.GetUserXaiApiKeyStatus.Response statusResponse) =>
      new(
        visible: statusResponse.Visible,
        xaiByokMode: statusResponse.XaiByokMode,
        configured: statusResponse.Configured,
        needsReplacement: statusResponse.NeedsReplacement,
        canChange: statusResponse.CanChange,
        storageAvailable: statusResponse.StorageAvailable,
        supersededByHost: statusResponse.SupersededByHost,
        suffix: statusResponse.Suffix);
  }
}
