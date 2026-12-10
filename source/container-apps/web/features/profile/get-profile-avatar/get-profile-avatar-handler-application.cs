#region Purpose
// Returns the signed-in profile's stored avatar bytes, or 404 when none is stored.
#endregion

#region Design
// Does not create a profile. A person with no custom avatar gets 404 so the UI keeps the
// Multiavatar from GetProfile. The stream wraps the stored bytes. The endpoint disposes it
// after writing.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

using static TimeWarp.Architecture.Features.Profiles.GetProfileAvatar;

public sealed class GetProfileAvatar
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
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
      Query request,
      CancellationToken cancellationToken)
    {
      _ = request;
      PrincipalId? principalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (principalId is null)
      {
        return ProfileProblems.Unauthenticated();
      }

      var profileId = ProfileId.From(principalId.Value.Value);
      StoredProfileAvatar? storedProfileAvatar = await ProfileAvatarStore.GetAsync(profileId, cancellationToken).ConfigureAwait(false);
      if (storedProfileAvatar is null)
      {
        return ProfileProblems.AvatarNotFound();
      }

      return new Response(
        new MemoryStream(storedProfileAvatar.Bytes, writable: false),
        storedProfileAvatar.ContentType,
        storedProfileAvatar.Hash);
    }
  }
}
