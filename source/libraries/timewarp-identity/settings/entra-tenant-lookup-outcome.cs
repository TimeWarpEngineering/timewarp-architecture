#region Purpose
// Typed outcome of a domain to Entra tenant-id lookup.
#endregion

#region Design
// Each failure the admin can see is its own value. Callers must not collapse these to null.
// Found and NotFound are the only outcomes EntraTenantResolver caches.
#endregion

namespace TimeWarp.Identity;

public enum EntraTenantLookupOutcome
{
  Found,

  NotFound,

  InvalidDomain,

  NetworkFailure,

  Timeout,

  UnexpectedStatus,

  UnexpectedIssuer,
}
