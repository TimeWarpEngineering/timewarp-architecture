#region Purpose
// Run all account merge steps in the same retryable transaction as the identity update.
#endregion

#region Design
// Check the durable receipt under both locks. A replay after a lost commit reply sees its
// own key before checking the now-retired principal and skips the entire operation.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed class EfMergeBoundary(PostgresDbContext postgresDbContext) : IMergeBoundary
{
  public static void ConfigureDurableMerge(IServiceCollection serviceCollection)
  {
    Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.RemoveAll<IMergeBoundary>(serviceCollection);
    serviceCollection.AddScoped<IMergeBoundary, EfMergeBoundary>();
    serviceCollection.AddScoped<IAccountMergeStep, FeedbackMergeStep>();
  }

  public async Task RunAsync(MergeRequest mergeRequest, Func<Task> apply, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    ArgumentNullException.ThrowIfNull(apply);
    try
    {
      await PrincipalWriteGuard.ExecuteAsync(postgresDbContext, mergeRequest.SourcePrincipalId, async () =>
      {
        if (await postgresDbContext.AccountMergesDbSet.AsNoTracking()
          .AnyAsync(accountMerge => accountMerge.Id == mergeRequest.Key, cancellationToken).ConfigureAwait(false))
        {
          return;
        }

        await apply().ConfigureAwait(false);
        postgresDbContext.AccountMergesDbSet.Add(new AccountMerge(mergeRequest.Key,
          mergeRequest.SourcePrincipalId, mergeRequest.TargetPrincipalId, mergeRequest.CredentialId, mergeRequest.At));
        await postgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      }, cancellationToken, mergeRequest.TargetPrincipalId).ConfigureAwait(false);
    }
    catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
    {
      throw new ConcurrencyConflictException("An account changed during the merge.", dbUpdateConcurrencyException);
    }
  }
}
