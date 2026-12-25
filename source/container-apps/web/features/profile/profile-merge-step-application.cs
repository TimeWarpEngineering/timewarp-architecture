#region Purpose
// Apply the account merge policy for profile before the source account retires.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public sealed class ProfileMergeStep(IProfileStore profileStore, IProfileAvatarStore profileAvatarStore) : IAccountMergeStep
{
  public async Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    PrincipalId sourcePrincipalId = mergeRequest.SourcePrincipalId;
    PrincipalId targetPrincipalId = mergeRequest.TargetPrincipalId;
    var sourceProfileId = ProfileId.From(sourcePrincipalId.Value);
    var targetProfileId = ProfileId.From(targetPrincipalId.Value);
    Profile? sourceProfile = await profileStore.FindAsync(sourceProfileId, cancellationToken).ConfigureAwait(false);
    if (sourceProfile is null)
    {
      return;
    }

    Profile? targetProfile = await profileStore.FindAsync(targetProfileId, cancellationToken).ConfigureAwait(false);
    if (targetProfile is null)
    {
      targetProfile = Profile.Create(targetProfileId, sourceProfile.DisplayName, sourceProfile.Language, sourceProfile.Region, sourceProfile.Theme);
      targetProfile.SetEmail(sourceProfile.Email);
      if (sourceProfile.Notifications) targetProfile.EnableNotifications();
      else targetProfile.DisableNotifications();
      await profileStore.AddAsync(targetProfile, cancellationToken).ConfigureAwait(false);
    }
    else
    {
      if (targetProfile.DisplayName == ProfilePreferenceDefaults.DisplayName) targetProfile.Rename(sourceProfile.DisplayName);
      if (string.IsNullOrWhiteSpace(targetProfile.Email)) targetProfile.SetEmail(sourceProfile.Email);
      await profileStore.UpdateAsync(targetProfile, cancellationToken).ConfigureAwait(false);
    }

    StoredProfileAvatar? storedProfileAvatar = await profileAvatarStore.GetAsync(sourceProfileId, cancellationToken).ConfigureAwait(false);
    if (storedProfileAvatar is not null)
    {
      if (await profileAvatarStore.GetHashAsync(targetProfileId, cancellationToken).ConfigureAwait(false) is null)
      {
        await profileAvatarStore.SaveAsync(storedProfileAvatar with { ProfileId = targetProfileId }, cancellationToken).ConfigureAwait(false);
      }

      await profileAvatarStore.DeleteAsync(sourceProfileId, cancellationToken).ConfigureAwait(false);
    }

    await profileStore.RemoveAsync(sourceProfileId, cancellationToken).ConfigureAwait(false);
  }
}
