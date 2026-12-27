#region Purpose
// Coordinate a proved account merge across the stores that own account data.
#endregion

#region Design
// The durable boundary surrounds proof revalidation, every step, retirement and the receipt.
// In memory one semaphore serializes merges, role assignments and role definition edits
// through IRoleStore.ExecuteRoleWriteAsync. Validate before any mutation and retire last.
// Development stores cannot undo earlier steps if a later step fails.
#endregion

namespace TimeWarp.Architecture.Features;

public sealed record MergeRequest(
  string Key, PrincipalId SourcePrincipalId, PrincipalId TargetPrincipalId, CredentialId CredentialId, DateTimeOffset At);

public interface IAccountMergeStep
{
  bool RequiresOriginalRoles => false;

  Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken);
}

public interface IMergeBoundary
{
  Task RunAsync(MergeRequest mergeRequest, Func<Task> apply, CancellationToken cancellationToken);
}

public sealed class MemoryMergeBoundary : IMergeBoundary, IDisposable
{
  private readonly SemaphoreSlim SemaphoreSlim = new(1, 1);
  private readonly AsyncLocal<bool> InsideMergeAsyncLocal = new();
  private readonly HashSet<PrincipalId> Retired = [];

  internal static MemoryMergeBoundary StandaloneMemoryMergeBoundary { get; } = new();

  internal async Task WriteAsync(PrincipalId? principalId, Func<Task> write, CancellationToken cancellationToken)
  {
    if (InsideMergeAsyncLocal.Value)
    {
      await write().ConfigureAwait(false);
      return;
    }

    await SemaphoreSlim.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      if (principalId is { } ownerPrincipalId && Retired.Contains(ownerPrincipalId)) throw new MergedAccountException();
      await write().ConfigureAwait(false);
    }
    finally
    {
      SemaphoreSlim.Release();
    }
  }

  public async Task RunAsync(MergeRequest mergeRequest, Func<Task> apply, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    ArgumentNullException.ThrowIfNull(apply);
    await SemaphoreSlim.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      InsideMergeAsyncLocal.Value = true;
      await apply().ConfigureAwait(false);
      Retired.Add(mergeRequest.SourcePrincipalId);
    }
    finally
    {
      InsideMergeAsyncLocal.Value = false;
      SemaphoreSlim.Release();
    }
  }

  public void Dispose() => SemaphoreSlim.Dispose();
}

public sealed class AccountMerger(
  IPrincipalStore principalStore,
  IMergeBoundary mergeBoundary,
  IEnumerable<IAccountMergeStep> steps)
{
  public Task MergeAsync(Credential credential, PrincipalId targetPrincipalId, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(credential);
    MergeRequest mergeRequest = new($"merge:{Guid.NewGuid():N}", credential.PrincipalId, targetPrincipalId, credential.Id, DateTimeOffset.UtcNow);
    return mergeBoundary.RunAsync(mergeRequest, async () =>
    {
      Principal? sourcePrincipal = await principalStore.GetPrincipalAsync(mergeRequest.SourcePrincipalId, cancellationToken).ConfigureAwait(false);
      Principal? targetPrincipal = await principalStore.GetPrincipalAsync(targetPrincipalId, cancellationToken).ConfigureAwait(false);
      Credential? proofCredential = await principalStore.GetCredentialAsync(mergeRequest.CredentialId, cancellationToken).ConfigureAwait(false);
      if (sourcePrincipal is not { IsActive: true, PrincipalKind: PrincipalKind.Human }
          || targetPrincipal is not { IsActive: true, PrincipalKind: PrincipalKind.Human }
          || sourcePrincipal.Id == targetPrincipalId
          || proofCredential is not { IsRevoked: false } || proofCredential.PrincipalId != sourcePrincipal.Id)
      {
        throw new InvalidOperationException("A merge requires two active human accounts and a current credential.");
      }

      foreach (IAccountMergeStep accountMergeStep in steps.OrderByDescending(accountMergeStep => accountMergeStep.RequiresOriginalRoles))
      {
        await accountMergeStep.ApplyAsync(mergeRequest, cancellationToken).ConfigureAwait(false);
      }

      await principalStore.MergePrincipalAsync(sourcePrincipal.Id, targetPrincipalId, cancellationToken).ConfigureAwait(false);
    }, cancellationToken);
  }
}
