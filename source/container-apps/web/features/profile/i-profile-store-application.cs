#region Purpose
// Application port for Profile persistence — handlers never take DbContext.
#endregion

#region Design
// Task 148 D4: dual-mode store behind IProfileStore so application stays free of EF.
//   - InMemoryProfileStore singleton is the zero-infra default (InMemoryProfileStoresModule).
//   - EfProfileStore scoped replaces it when PostgresDbModule sees a connection string.
// Find/Add for GetProfile create-if-missing; Update for UpdateProfile (task 205).
// ProfileId is 1:1 with the authenticated UserId (Profile.Create(ProfileId, …)).
// Task 328: FindMany/Search are read-only admin directory queries behind IProfileDirectory.
// Search is a case-insensitive contains match on DisplayName or Email, not paged: the admin
// list is small.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public interface IProfileStore
{
  Task<Profile?> FindAsync(ProfileId profileId, CancellationToken cancellationToken = default);

  Task<IReadOnlyList<Profile>> FindManyAsync(IReadOnlyCollection<ProfileId> ids, CancellationToken cancellationToken = default);

  Task<IReadOnlyList<Profile>> SearchAsync(string term, CancellationToken cancellationToken = default);

  Task RemoveAsync(ProfileId profileId, CancellationToken cancellationToken);

  Task AddAsync(Profile profile, CancellationToken cancellationToken = default);

  Task UpdateAsync(Profile profile, CancellationToken cancellationToken = default);
}
