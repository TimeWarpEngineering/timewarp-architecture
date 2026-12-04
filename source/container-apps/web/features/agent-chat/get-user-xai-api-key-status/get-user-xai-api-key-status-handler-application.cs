#region Purpose
// Returns the signed-in user's xAI API key status. Does not return the key.
#endregion

#region Design
// The endpoint policy already requires profile.read. A missing principal is still 401. The
// service decides Off, storage, and the suffix. The plaintext is not copied onto the response.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.GetUserXaiApiKeyStatus;

public sealed class GetUserXaiApiKeyStatus
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IUserXaiApiKey KeysUserXaiApiKey;

    public Handler(ICurrentPrincipalAccessor currentPrincipalAccessor, IUserXaiApiKey userXaiApiKey)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysUserXaiApiKey = userXaiApiKey;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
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

      OneOf<UserXaiApiKeyStatus, SharedProblemDetails> status =
        await KeysUserXaiApiKey.GetStatusAsync(principalId.Value.Value, cancellationToken).ConfigureAwait(false);
      return status.Match<OneOf<Response, SharedProblemDetails>>(
        statusValue => ToResponse(statusValue),
        problem => problem);
    }
  }

  internal static Response ToResponse(UserXaiApiKeyStatus userXaiApiKeyStatus) =>
    new(
      visible: userXaiApiKeyStatus.Visible,
      xaiByokMode: userXaiApiKeyStatus.XaiByokMode,
      configured: userXaiApiKeyStatus.Configured,
      needsReplacement: userXaiApiKeyStatus.NeedsReplacement,
      canChange: userXaiApiKeyStatus.CanChange,
      storageAvailable: userXaiApiKeyStatus.StorageAvailable,
      supersededByHost: userXaiApiKeyStatus.SupersededByHost,
      suffix: userXaiApiKeyStatus.Suffix);
}
