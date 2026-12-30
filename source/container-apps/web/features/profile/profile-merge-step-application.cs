#region Purpose
// Apply the account merge policy for profile before the source account retires.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public sealed class ProfileMergeStep(IProfileStore profileStore, IProfileAvatarStore profileAvatarStore, IPrincipalStore? principalStore = null) : IAccountMergeStep
{
  public async Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    PrincipalId sourcePrincipalId = mergeRequest.SourcePrincipalId;
    PrincipalId targetPrincipalId = mergeRequest.TargetPrincipalId;
    var sourceProfileId = ProfileId.From(sourcePrincipalId.Value);
    var targetProfileId = ProfileId.From(targetPrincipalId.Value);
    Profile? sourceProfile = await profileStore.FindAsync(sourceProfileId, cancellationToken).ConfigureAwait(false);
    Profile? targetProfile = await profileStore.FindAsync(targetProfileId, cancellationToken).ConfigureAwait(false);
    bool create = targetProfile is null;
    if (targetProfile is null)
    {
      string? registeredName = principalStore is null ? null :
        (await principalStore.GetPrincipalAsync(targetPrincipalId, cancellationToken).ConfigureAwait(false))?.DisplayName;
      targetProfile = ProfilePreferenceDefaults.Create(targetProfileId, registeredName);
      if (sourceProfile is not null)
      {
        targetProfile.SetLanguage(sourceProfile.Language);
        targetProfile.SetRegion(sourceProfile.Region);
        targetProfile.SetTheme(sourceProfile.Theme);
        if (sourceProfile.Notifications) targetProfile.EnableNotifications();
      }
    }

    if (sourceProfile is null)
    {
      if (principalStore is null) return;
      string? sourceName = (await principalStore.GetPrincipalAsync(sourcePrincipalId, cancellationToken).ConfigureAwait(false))?.DisplayName;
      if (sourceName is null) return;
      sourceProfile = ProfilePreferenceDefaults.Create(sourceProfileId, sourceName);
    }

    if (sourceProfile.ProfileNameSource > targetProfile.ProfileNameSource)
    {
      targetProfile.Rename(sourceProfile.DisplayName, sourceProfile.ProfileNameSource);
    }

    if (string.IsNullOrWhiteSpace(targetProfile.Email)) targetProfile.SetEmail(sourceProfile.Email);
    if (create) await profileStore.AddAsync(targetProfile, cancellationToken).ConfigureAwait(false);
    else await profileStore.UpdateAsync(targetProfile, cancellationToken).ConfigureAwait(false);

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
