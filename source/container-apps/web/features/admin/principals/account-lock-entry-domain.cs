#region Purpose
// Preserve each change of account access independently of later changes and merges.
#endregion

namespace TimeWarp.Architecture.Features;

public sealed record AccountLockEntry(
  long Id, PrincipalId PrincipalId, bool IsLocked, string Actor, DateTimeOffset ChangedAt);
