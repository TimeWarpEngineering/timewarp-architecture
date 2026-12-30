#region Purpose
// Provide read-only admin profile lookups and a separate startup port to backfill names.
#endregion

#region Design
// Task 328. Why a platform port: Admin.Principals must not reference the Profile product slice
// (TWA0009, same assembly), so the port lives outside SliceRoot, like IProfileEmailLookup, and
// the profile slice implements it against IProfileStore.
// PII: entries carry display name and email. The port does no authorization; the caller gates
// on admin.profiles.read before asking and before returning any field.
// Read-only: there is no create-on-read, unlike GetProfile. A principal with no profile row is
// absent from FindManyAsync, and an empty PrincipalId is ignored.
#endregion

namespace TimeWarp.Architecture.Abstractions;

public interface IProfileDirectory
{
  ProfileDirectoryEntry DefaultFor(Principal principal);

  Task<IReadOnlyDictionary<PrincipalId, ProfileDirectoryEntry>> FindManyAsync(
    IReadOnlyCollection<PrincipalId> principalIds,
    CancellationToken cancellationToken = default);
}

public interface IProfileNameBackfill
{
  Task ApplyAsync(CancellationToken cancellationToken);
}
