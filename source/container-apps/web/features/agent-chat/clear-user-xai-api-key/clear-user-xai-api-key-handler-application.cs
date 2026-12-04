#region Purpose
// Clears the signed-in user's stored xAI API key.
#endregion

#region Design
// A missing row still succeeds and is audited. The response is the status after the clear.
// Off is 409 from the service and does not touch the row.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.ClearUserXaiApiKey;

public sealed class ClearUserXaiApiKey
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
      _ = request;
      PrincipalId? principalId = await CurrentPrincipalAccessor
        .GetCurrentPrincipalIdAsync(cancellationToken)
        .ConfigureAwait(false);
      if (principalId is null)
      {
        return XaiApiKeyProblems.Unauthenticated();
      }

      OneOf<UserXaiApiKeyStatus, SharedProblemDetails> result = await KeysUserXaiApiKey
        .ClearAsync(principalId.Value.Value, cancellationToken)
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
