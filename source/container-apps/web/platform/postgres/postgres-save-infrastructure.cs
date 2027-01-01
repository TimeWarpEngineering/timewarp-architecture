#region Purpose
// Resolve a lost commit reply before replaying a Postgres write.
#endregion

#region Design
// The top-level transaction id identifies this attempt even if another writer supplies the
// same id, version and values, or changes the row again before verification. Capture it only
// after the body returns. Until then a failure cannot have committed. On retry ask Postgres
// about that exact transaction before touching tracked state or repeating a conditional write.
// Keep the id through transient verification failures. Only an aborted transaction is safe to
// replay. A still-running commit uses the policy's bounded retries. Unknown status fails closed.
// A caller-owned transaction owns verification. Standalone tracked saves defer acceptance so
// an aborted attempt can reuse the original concurrency values. Guarded writes instead reload
// their state inside the transaction and retain their original result on a confirmed commit.
#endregion

namespace TimeWarp.Architecture.Persistence;

internal static class PostgresSave
{
  public static async Task SaveAsync(PostgresDbContext postgresDbContext, CancellationToken cancellationToken)
  {
    if (postgresDbContext.Database.CurrentTransaction is not null)
    {
      await postgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      return;
    }

    await ExecuteAsync(postgresDbContext,
      () => postgresDbContext.SaveChangesAsync(acceptAllChangesOnSuccess: false, cancellationToken),
      cancellationToken).ConfigureAwait(false);
    postgresDbContext.ChangeTracker.AcceptAllChanges();
  }

  public static Task ExecuteAsync(PostgresDbContext postgresDbContext, Func<Task> write, CancellationToken cancellationToken)
  {
    if (postgresDbContext.Database.CurrentTransaction is not null)
    {
      return write();
    }

    Guid efTransactionId = default;
    string? transactionId = null;
    return postgresDbContext.Database.CreateExecutionStrategy().ExecuteAsync(async retryCancellationToken =>
    {
      if (transactionId is not null)
      {
        string? status = await postgresDbContext.Database.SqlQuery<string?>(
          $"SELECT pg_xact_status({transactionId}::xid8) AS \"Value\"")
          .SingleAsync(retryCancellationToken).ConfigureAwait(false);
        switch (status)
        {
          case "committed":
            postgresDbContext.ConfirmJobWake(efTransactionId);
            return;
          case "aborted":
            transactionId = null;
            break;
          case "in progress":
            throw new TimeoutException("Waiting for the previous Postgres commit to finish.");
          default:
            throw new InvalidOperationException("Postgres could not determine the outcome of the previous commit.");
        }
      }

      await using IDbContextTransaction dbContextTransaction = await postgresDbContext.Database
        .BeginTransactionAsync(retryCancellationToken).ConfigureAwait(false);
      await write().ConfigureAwait(false);
      transactionId = await postgresDbContext.Database.SqlQuery<string>(
        $"SELECT pg_current_xact_id()::text AS \"Value\"")
        .SingleAsync(retryCancellationToken).ConfigureAwait(false);
      efTransactionId = dbContextTransaction.TransactionId;
      await dbContextTransaction.CommitAsync(retryCancellationToken).ConfigureAwait(false);
    }, cancellationToken);
  }
}
