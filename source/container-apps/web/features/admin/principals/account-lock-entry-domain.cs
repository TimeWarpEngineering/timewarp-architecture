#region Purpose
// Preserve who changed account access independently of later changes and merges.
#endregion

namespace TimeWarp.Architecture.Features;

public sealed class AccountLockEntry
{
  private AccountLockEntry() { }

  public long Id { get; }
  public PrincipalId PrincipalId { get; private init; }
  public bool IsLocked { get; private init; }
  public PrincipalId? ActorPrincipalId { get; private init; }
  public PrincipalId? SubjectPrincipalId { get; private init; }
  public string? SyncName { get; private init; }
  public DateTimeOffset ChangedAt { get; private init; }

  public static AccountLockEntry FromPrincipal(
    PrincipalId principalId, bool isLocked, DateTimeOffset changedAt, PrincipalId actorPrincipalId, PrincipalId? subjectPrincipalId) =>
    new()
    {
      PrincipalId = principalId, IsLocked = isLocked, ChangedAt = changedAt,
      ActorPrincipalId = actorPrincipalId, SubjectPrincipalId = subjectPrincipalId
    };

  public static AccountLockEntry FromSync(PrincipalId principalId, bool isLocked, DateTimeOffset changedAt, string syncName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(syncName);
    return new() { PrincipalId = principalId, IsLocked = isLocked, ChangedAt = changedAt, SyncName = syncName };
  }
}
