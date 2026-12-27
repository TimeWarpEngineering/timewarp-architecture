#region Purpose
// Resolves feedback owners' display names for admin views, gated on admin.profiles.read.
#endregion

#region Design
// Task 336. Feedback reaches profiles only through the platform port IProfileDirectory
// (TWA0009), in one FindManyAsync batch over the distinct owner ids of a page or an item;
// never per row. The caller's admin.profiles.read is checked through CallerPermissionCheck,
// which picks the evaluation by caller (task 378 review M1, task 409 review M1): an ordinary
// agent token on its own scopes only, so a human role that holds admin.profiles.read does not
// name owners for a feedback:read token; a human session on its roles; a linked agent acting for
// its human on that human's permissions ∩ the grant. Without the permission (or without a
// caller) the directory is not asked at all and the result is empty, so no PII is read or
// returned. A missing profile row is simply absent from the
// result. Only the display name is exposed; the email stays on the principal detail page
// (task 328), which the owner cell links to. Scoped: one instance per request, and the
// permission answer is cached for that request.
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

    IReadOnlyDictionary<PrincipalId, ProfileDirectoryEntry> profiles = await ProfileDirectory
      .FindManyAsync(distinct, cancellationToken)
      .ConfigureAwait(false);
    return profiles.ToDictionary(static keyValuePair => keyValuePair.Key, static keyValuePair => keyValuePair.Value.DisplayName);
  }

  public async Task<string?> FindAsync(PrincipalId ownerPrincipalId, CancellationToken cancellationToken)
  {
    IReadOnlyDictionary<PrincipalId, string> names = await FindManyAsync([ownerPrincipalId], cancellationToken)
      .ConfigureAwait(false);
    return names.TryGetValue(ownerPrincipalId, out string? name) ? name : null;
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
