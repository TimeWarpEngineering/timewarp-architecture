#region Purpose
// Persistence port for the singleton site-settings aggregate — hosts supply EF; tests use in-memory.
#endregion

#region Design
// copies IPrincipalStore: snapshot-on-get, store-owned Version CAS, ConcurrencyConflictException
// on mismatch. Schema lives alongside identity (table identity.site_settings), never in principals.
// GetAsync returns null when the store is empty — creating the default row is a host concern
// (SiteSettings.Create, nothing copied from configuration), not this port. AddAsync is the
// empty-store insert (throws if the singleton already exists). UpdateAsync is the admin write path
// the task names: compare incoming Version to stored; mismatch throws and leaves stored state
// untouched; match persists Snapshot(EntityVersion.Next). The caller's in-hand instance is not
// advanced. Unknown id (not the singleton, or missing row on Update) is InvalidOperationException.
// Snapshot-on-get is required so two callers can disagree about Version. Add persists Version as-is
// (0 for Create). Products replace IEntraSignInPolicy in DI; they do not have to replace this store.
// GetAsync: The singleton row, or null when the store has never been seeded.
#endregion

namespace TimeWarp.Identity;

public interface ISiteSettingsStore
{
  Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default);

  Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default);

  Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default);
}
