#region Purpose
// Process-lifetime IProfileAvatarStore for hosts that have no Postgres connection.
#endregion

#region Design
// ConcurrentDictionary keyed by ProfileId, same lifetime as InMemoryProfileStore.
// Save copies the bytes so a later change to the caller's buffer cannot change the stored
// image. Delete of a missing key is a no-op.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public sealed class InMemoryProfileAvatarStore(MemoryMergeBoundary? memoryMergeBoundary = null) : IProfileAvatarStore
{
  private readonly ConcurrentDictionary<ProfileId, StoredProfileAvatar> Avatars = new();

  public Task<string?> GetHashAsync(ProfileId profileId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    Avatars.TryGetValue(profileId, out StoredProfileAvatar? storedProfileAvatar);
    return Task.FromResult(storedProfileAvatar?.Hash);
  }

  public Task<StoredProfileAvatar?> GetAsync(ProfileId profileId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    Avatars.TryGetValue(profileId, out StoredProfileAvatar? storedProfileAvatar);
    return Task.FromResult(storedProfileAvatar);
  }

  public Task SaveAsync(StoredProfileAvatar storedProfileAvatar, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(storedProfileAvatar);
    return memoryMergeBoundary is null
      ? SaveUnderLockAsync(storedProfileAvatar, cancellationToken)
      : memoryMergeBoundary.WriteAsync(PrincipalId.From(storedProfileAvatar.ProfileId.Value), () => SaveUnderLockAsync(storedProfileAvatar, cancellationToken), cancellationToken);
  }

  private Task SaveUnderLockAsync(StoredProfileAvatar storedProfileAvatar, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(storedProfileAvatar);
    ArgumentNullException.ThrowIfNull(storedProfileAvatar.Bytes);
    cancellationToken.ThrowIfCancellationRequested();
    Avatars[storedProfileAvatar.ProfileId] = storedProfileAvatar with { Bytes = [.. storedProfileAvatar.Bytes] };
    return Task.CompletedTask;
  }

  public Task DeleteAsync(ProfileId profileId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    Avatars.TryRemove(profileId, out _);
    return Task.CompletedTask;
  }
}
