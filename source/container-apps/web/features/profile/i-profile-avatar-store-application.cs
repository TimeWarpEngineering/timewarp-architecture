#region Purpose
// Application port for a profile's custom avatar, separate from the Profile aggregate.
#endregion

#region Design
// GetProfile asks for the hash only. The image bytes stay out of that query. Get loads the
// row for the download. Save replaces any row for that profile. Delete of a missing row
// succeeds. InMemoryProfileAvatarStore is the zero-infra default. EfProfileAvatarStore
// replaces it when a Postgres connection string is present.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public sealed record StoredProfileAvatar(
  ProfileId ProfileId,
  string ContentType,
  string Hash,
  byte[] Bytes,
  DateTimeOffset UpdatedAtUtc);

public interface IProfileAvatarStore
{
  Task<string?> GetHashAsync(ProfileId profileId, CancellationToken cancellationToken = default);

  Task<StoredProfileAvatar?> GetAsync(ProfileId profileId, CancellationToken cancellationToken = default);

  Task SaveAsync(StoredProfileAvatar storedProfileAvatar, CancellationToken cancellationToken = default);

  Task DeleteAsync(ProfileId profileId, CancellationToken cancellationToken = default);
}
