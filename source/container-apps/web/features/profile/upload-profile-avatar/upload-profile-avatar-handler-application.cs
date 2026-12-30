#region Purpose
// Stores a validated avatar for the signed-in profile and returns its versioned URL.
#endregion

#region Design
// Bytes are checked before any profile row is created, so a rejected upload does not insert
// a profile. The profile row is created when it is missing because the Postgres avatar row
// references it. The in-memory store has no foreign key; creating the profile keeps the two
// stores on the same shape. The hash is the first 16 hex characters of SHA-256. Save replaces
// the previous image.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

using static TimeWarp.Architecture.Features.Profiles.UploadProfileAvatar;

public sealed class UploadProfileAvatar
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IProfileStore ProfileStore;
    private readonly IProfileAvatarStore ProfileAvatarStore;

    private readonly IPrincipalStore? PrincipalStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IProfileStore profileStore,
      IProfileAvatarStore profileAvatarStore,
      IPrincipalStore? principalStore = null)
    {
      PrincipalStore = principalStore;
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      ProfileStore = profileStore;
      ProfileAvatarStore = profileAvatarStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command request,
      CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(request);
      PrincipalId? principalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (principalId is null)
      {
        return ProfileProblems.Unauthenticated();
      }

      OneOf<ProfileAvatarAccepted, SharedProblemDetails> read =
        await ProfileAvatarContent.ReadAsync(request.ContentStream, cancellationToken).ConfigureAwait(false);
      if (read.TryPickT1(out SharedProblemDetails sharedProblemDetails, out ProfileAvatarAccepted profileAvatarAccepted))
      {
        return sharedProblemDetails;
      }

      var profileId = ProfileId.From(principalId.Value.Value);
      await EnsureProfileAsync(profileId, cancellationToken).ConfigureAwait(false);

      string hash = ProfileAvatarHash.Compute(profileAvatarAccepted.Bytes);
      await ProfileAvatarStore.SaveAsync(
        new StoredProfileAvatar(
          profileId,
          profileAvatarAccepted.ProfileAvatarVerdict.ContentType,
          hash,
          profileAvatarAccepted.Bytes,
          DateTimeOffset.UtcNow),
        cancellationToken).ConfigureAwait(false);

      return new Response(ProfileAvatarUrls.ForHash(hash), hasCustomAvatar: true);
    }

    private async Task EnsureProfileAsync(ProfileId profileId, CancellationToken cancellationToken)
    {
      Profile? profile = await ProfileStore.FindAsync(profileId, cancellationToken).ConfigureAwait(false);
      if (profile is not null)
      {
        return;
      }

      string? registeredName = PrincipalStore is null ? null :
        (await PrincipalStore.GetPrincipalAsync(PrincipalId.From(profileId.Value), cancellationToken).ConfigureAwait(false))?.DisplayName;
      profile = ProfilePreferenceDefaults.Create(profileId, registeredName);

      try
      {
        await ProfileStore.AddAsync(profile, cancellationToken).ConfigureAwait(false);
      }
      catch (InvalidOperationException)
      {
        profile = await ProfileStore.FindAsync(profileId, cancellationToken).ConfigureAwait(false);
        if (profile is null)
        {
          throw new InvalidOperationException($"Profile '{profileId}' create raced but re-find returned null.");
        }
      }
    }
  }
}
