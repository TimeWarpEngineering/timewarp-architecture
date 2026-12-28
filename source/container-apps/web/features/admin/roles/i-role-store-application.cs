#region Purpose
// Application port for Role persistence: handlers load, mutate, and save the Role aggregate through it.
#endregion

#region Design
// IProfileStore shape (task 473): Find/FindMany/List for reads, Add/Update/Remove for writes, and
// each write saves inside the call (no separate SaveChanges, so there is one save path and
// AggregateDbContext's invariants and Version hook always run).
//   - InMemoryRoleStore singleton is the zero-infra default (InMemoryRoleStoresModule), seeded
//     with the four product roles and RolePermissionSeed grants.
//   - EfRoleStore scoped replaces it when PostgresDbModule sees a connection string.
// ExecuteRoleWriteAsync serializes read, decision and save with assignment changes. Even a
// details or scopes edit saves the full aggregate and must never replay stale permissions.
// Reads hand back snapshots: mutating a returned Role changes nothing until UpdateAsync.
// Add throws on a duplicate id. Update and Remove throw when the id is unknown. Remove calls
// Role.EnsureRemovable, so a product role is never deleted whatever the caller checked.
// List is the full set, small by construction (four product roles plus admin-created ones);
// GetRoles filters and orders it in the handler.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Application;

public interface IRoleStore
{
  Task<TResult> ExecuteRoleWriteAsync<TResult>(Func<Task<TResult>> write, CancellationToken cancellationToken);

  Task<Role?> FindAsync(RoleId roleId, CancellationToken cancellationToken = default);

  Task<IReadOnlyList<Role>> FindManyAsync(IReadOnlyCollection<RoleId> ids, CancellationToken cancellationToken = default);

  Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken = default);

  Task AddAsync(Role role, CancellationToken cancellationToken = default);

  Task UpdateAsync(Role role, CancellationToken cancellationToken = default);

  Task RemoveAsync(RoleId roleId, CancellationToken cancellationToken = default);
}
