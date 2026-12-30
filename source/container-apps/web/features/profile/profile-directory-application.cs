#region Purpose
// IProfileDirectory backed by the current IProfileStore.
#endregion

#region Design
// Task 328. Scoped so it follows the store swap (singleton in-memory, scoped EF), like
// ProfileEmailLookup. Read-only: nothing here inserts a profile. Guid.Empty is dropped before
// the store is asked. No authorization here; the admin handlers gate on admin.profiles.read.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public sealed class ProfileDirectory : IProfileDirectory
{
  private readonly IProfileStore ProfileStore;

  public ProfileDirectory(IProfileStore profileStore)
  {
    ProfileStore = profileStore;
  }

  public ProfileDirectoryEntry DefaultFor(Principal principal)
  {
    ArgumentNullException.ThrowIfNull(principal);
    return ToEntry(ProfilePreferenceDefaults.Create(ProfileId.From(principal.Id.Value),
      principal.MergedIntoPrincipalId is null ? principal.DisplayName : null));
  }

  public async Task<IReadOnlyDictionary<PrincipalId, ProfileDirectoryEntry>> FindManyAsync(
    IReadOnlyCollection<PrincipalId> principalIds,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(principalIds);
    ProfileId[] ids = [.. principalIds.Where(static principalId => !principalId.IsEmpty).Distinct().Select(static principalId => ProfileId.From(principalId.Value))];
    if (ids.Length == 0)
    {
      return new Dictionary<PrincipalId, ProfileDirectoryEntry>();
    }

    IReadOnlyList<Profile> profiles = await ProfileStore.FindManyAsync(ids, cancellationToken).ConfigureAwait(false);
    return profiles.ToDictionary(static profile => PrincipalId.From(profile.Id.Value), ToEntry);
  }

  public async Task<IReadOnlyList<PrincipalId>> SearchAsync(string term, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(term);
    IReadOnlyList<Profile> profiles = await ProfileStore.SearchAsync(term.Trim(), cancellationToken).ConfigureAwait(false);
    return [.. profiles.Select(static profile => PrincipalId.From(profile.Id.Value))];
  }

  private static ProfileDirectoryEntry ToEntry(Profile profile) =>
    new(
      PrincipalId.From(profile.Id.Value),
      profile.DisplayName,
      profile.Email,
      profile.Language,
      profile.Region,
      profile.Theme,
      profile.Notifications);
}
