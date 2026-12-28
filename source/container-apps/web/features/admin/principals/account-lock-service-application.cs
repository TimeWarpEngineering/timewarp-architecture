#region Purpose
// Apply the same lock policy to administrator requests and trusted directory jobs.
#endregion

#region Design
// The product calls the identity library’s IsQuarantined flag a lock. Quarantine and
// ClearQuarantine suspend and restore access without removing credentials or roles.
// RunAsync serializes with merges and role edits. Read and decide inside the boundary,
// including on transaction retries. Repeating a desired state creates no history entry.
#endregion

namespace TimeWarp.Architecture.Features;

public interface IAccountLockStore
{
  Task RunAsync(PrincipalId principalId, Func<Task<AccountLockEntry?>> change, CancellationToken cancellationToken);
  Task<List<AccountLockEntry>> HistoryAsync(PrincipalId principalId, CancellationToken cancellationToken);
}

public sealed class InMemoryAccountLockStore(MemoryMergeBoundary memoryMergeBoundary) : IAccountLockStore
{
  private readonly ConcurrentQueue<AccountLockEntry> Entries = new();

  public Task RunAsync(PrincipalId principalId, Func<Task<AccountLockEntry?>> change, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(change);
    return memoryMergeBoundary.WriteAsync(null, async () =>
    {
      if (await change().ConfigureAwait(false) is { } accountLockEntry) Entries.Enqueue(accountLockEntry);
    }, cancellationToken);
  }

  public Task<List<AccountLockEntry>> HistoryAsync(PrincipalId principalId, CancellationToken cancellationToken) =>
    Task.FromResult(Entries.Where(accountLockEntry => accountLockEntry.PrincipalId == principalId).Reverse().ToList());
}

public sealed class AccountLockService(
  IAccountLockStore accountLockStore,
  IPrincipalStore principalStore,
  IEffectiveRolesResolver effectiveRolesResolver,
  IRolePermissionStore rolePermissionStore,
  TimeProvider timeProvider)
{
  public Task<SharedProblemDetails?> SetFromSyncAsync(
    PrincipalId principalId, bool isLocked, string syncName, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(syncName);
    return SetAsync(principalId, isLocked,
      changedAt => AccountLockEntry.FromSync(principalId, isLocked, changedAt, syncName), cancellationToken, syncName);
  }

  internal async Task<SharedProblemDetails?> SetAsync(
    PrincipalId principalId, bool isLocked, Func<DateTimeOffset, AccountLockEntry> createEntry, CancellationToken cancellationToken, string? syncName = null)
  {
    SharedProblemDetails? sharedProblemDetails = null;
    await accountLockStore.RunAsync(principalId, async () =>
    {
      sharedProblemDetails = null;
      Principal? principal = await principalStore.GetPrincipalAsync(principalId, cancellationToken).ConfigureAwait(false);
      if (principal is null)
      {
        sharedProblemDetails = new SharedProblemDetails { Status = 404, Title = "Principal not found" };
        return null;
      }

      if (principal.MergedIntoPrincipalId is not null)
      {
        sharedProblemDetails = new SharedProblemDetails { Status = 409, Title = "Merged account", Detail = "Open the surviving account instead." };
        return null;
      }

      if (principal.IsQuarantined == isLocked) return null;
      if (!isLocked && syncName is not null)
      {
        AccountLockEntry? latestAccountLockEntry = (await accountLockStore.HistoryAsync(principalId, cancellationToken).ConfigureAwait(false)).FirstOrDefault();
        if (latestAccountLockEntry is not { IsLocked: true } || latestAccountLockEntry.SyncName != syncName) return null;
      }

      if (isLocked && principal.PrincipalKind == PrincipalKind.Human &&
          await AdminLockoutGuards.FindSoleAdministratorAsync(
            principalStore, effectiveRolesResolver, rolePermissionStore, cancellationToken).ConfigureAwait(false) == principalId)
      {
        sharedProblemDetails = AdminLockoutGuards.LastAdministratorConflict();
        return null;
      }

      AccountLockEntry accountLockEntry = createEntry(timeProvider.GetUtcNow());
      if (isLocked) principal.Quarantine();
      else principal.ClearQuarantine();
      await principalStore.UpdatePrincipalAsync(principal, cancellationToken).ConfigureAwait(false);
      return accountLockEntry;
    }, cancellationToken).ConfigureAwait(false);
    return sharedProblemDetails;
  }
}
