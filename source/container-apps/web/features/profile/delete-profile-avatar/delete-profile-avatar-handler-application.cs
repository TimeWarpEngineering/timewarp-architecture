#region Purpose
// Removes the signed-in profile's stored avatar and returns the Multiavatar data URI.
#endregion

#region Design
// Delete of a missing row succeeds. The data URI is GetProfile.Handler.GetAvatarDataUri, the
// same generator GetProfile uses when no custom avatar is stored.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

using static TimeWarp.Architecture.Features.Profiles.DeleteProfileAvatar;

public sealed class DeleteProfileAvatar
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IProfileAvatarStore ProfileAvatarStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IProfileAvatarStore profileAvatarStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      ProfileAvatarStore = profileAvatarStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command request,
      CancellationToken cancellationToken)
    {
      _ = request;
      PrincipalId? principalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (principalId is null)
      {
        return ProfileProblems.Unauthenticated();
      }

      var profileId = ProfileId.From(principalId.Value.Value);
      await ProfileAvatarStore.DeleteAsync(profileId, cancellationToken).ConfigureAwait(false);
      return new Response(GetProfile.Handler.GetAvatarDataUri(principalId.Value), hasCustomAvatar: false);
    }
  }
}
