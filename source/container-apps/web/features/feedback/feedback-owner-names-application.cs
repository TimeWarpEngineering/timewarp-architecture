#region Purpose
// Names feedback owners and resolves merged authors on admin threads.
#endregion

#region Design
// Lists batch owner profiles. For a thread, AdminAccountLookup follows author merges
// and batches the owner and surviving accounts together. Without admin.profiles.read
// the directory is never queried, but the thread still identifies surviving accounts by id.
// CallerPermissionCheck evaluates agent scopes, human roles or a linked agent's grant
// intersected with its human's permissions. The result is cached for this request.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

public sealed class FeedbackOwnerNames
{
  private static readonly IReadOnlyDictionary<PrincipalId, string> None = new Dictionary<PrincipalId, string>();

  private readonly CallerPermissionCheck CallerPermissionCheck;
  private readonly IProfileDirectory ProfileDirectory;
  private readonly IPrincipalStore PrincipalStore;
  private bool? CanReadProfiles;

  public FeedbackOwnerNames(
    CallerPermissionCheck callerPermissionCheck,
    IProfileDirectory profileDirectory,
    IPrincipalStore principalStore)
  {
    CallerPermissionCheck = callerPermissionCheck;
    ProfileDirectory = profileDirectory;
    PrincipalStore = principalStore;
  }

  internal async Task<AdminAccountLookup> ForThreadAsync(FeedbackItem feedbackItem, CancellationToken cancellationToken) =>
    await AdminAccountLookup.LoadAsync(
      PrincipalStore, ProfileDirectory, await CanReadProfilesAsync(cancellationToken).ConfigureAwait(false),
      feedbackItem.Activity.Select(static feedbackActivity => feedbackActivity.AuthorPrincipalId),
      [feedbackItem.OwnerPrincipalId], cancellationToken).ConfigureAwait(false);

  public async Task<IReadOnlyDictionary<PrincipalId, string>> FindManyAsync(
    IEnumerable<PrincipalId> ownerPrincipalIds,
    CancellationToken cancellationToken)
  {
    PrincipalId[] distinct = [.. ownerPrincipalIds.Where(static principalId => !principalId.IsEmpty).Distinct()];
    if (distinct.Length == 0 || !await CanReadProfilesAsync(cancellationToken).ConfigureAwait(false))
    {
      return None;
    }

    AdminAccountLookup adminAccountLookup = await AdminAccountLookup.LoadAsync(
      PrincipalStore, ProfileDirectory, true, [], distinct, cancellationToken).ConfigureAwait(false);
    return adminAccountLookup.Profiles.ToDictionary(static keyValuePair => keyValuePair.Key, static keyValuePair => keyValuePair.Value.DisplayName);
  }

  private async Task<bool> CanReadProfilesAsync(CancellationToken cancellationToken)
  {
    if (CanReadProfiles is { } cached)
    {
      return cached;
    }

    CanReadProfiles = await CallerPermissionCheck
      .HasAsync(PermissionIds.AdminProfilesRead, cancellationToken)
      .ConfigureAwait(false);
    return CanReadProfiles.Value;
  }
}
