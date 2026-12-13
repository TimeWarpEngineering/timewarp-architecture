#region Purpose
// EF IPaymentReferenceStore: the consume-once record of spent MPP references, shared by every replica through Postgres.
#endregion

#region Design
// Task 608. TryConsumeAsync is one INSERT ... ON CONFLICT ("Reference") DO NOTHING: one row
// affected means this call spent the reference, zero means another call (on this replica or any
// other) already had. The primary key does the check-and-record, so there is no lock and no
// read-then-write window. ON CONFLICT rather than catching the unique violation keeps a replay
// flood out of the EF error log and leaves the change tracker untouched. IsConsumedAsync is a
// read; MppRail uses it only as a cheap pre-check before the remote proof lookup, and the insert
// is still the authority. The method column is the replay key's prefix
// (ConsumedPaymentReference.MethodOf), so IPaymentReferenceStore keeps its one-argument shape and
// the published TimeWarp.402 package needs no change. The consumed time is the injected
// TimeProvider's UTC now (Npgsql writes timestamptz only from a zero offset). The SQL is
// ExecuteSqlRawAsync with positional parameters ({0}..{2}), never concatenated input.
// Scoped: depends on the scoped PostgresDbContext. PostgresDbModule registers it in place of the
// singleton InMemoryPaymentReferenceStore when a connection string is present.
// Retry: PostgresRetryPolicy may replay the insert after a dropped connection whose first attempt
// committed; that replay sees its own row and returns false, so the payer gets a refusal instead
// of a second call. That fails closed, which is the side a payment check should fail on.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class EfPaymentReferenceStore : IPaymentReferenceStore
{
  private readonly PostgresDbContext PostgresDbContext;
  private readonly TimeProvider TimeProvider;

  public EfPaymentReferenceStore(PostgresDbContext postgresDbContext, TimeProvider timeProvider)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
    TimeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
  }

  public async Task<bool> IsConsumedAsync(string reference, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(reference);
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.ConsumedPaymentReferencesDbSet
      .AsNoTracking()
      .AnyAsync(consumedPaymentReference => consumedPaymentReference.Reference == reference, cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<bool> TryConsumeAsync(string reference, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(reference);
    cancellationToken.ThrowIfCancellationRequested();
    var consumedPaymentReference = ConsumedPaymentReference.Create(reference, TimeProvider.GetUtcNow().ToUniversalTime());
    int inserted = await PostgresDbContext.Database
      .ExecuteSqlRawAsync(
        """
        INSERT INTO payments.consumed_payment_references ("Reference", "Method", "ConsumedAt")
        VALUES ({0}, {1}, {2})
        ON CONFLICT ("Reference") DO NOTHING
        """,
        [consumedPaymentReference.Reference, consumedPaymentReference.Method, consumedPaymentReference.ConsumedAt],
        cancellationToken)
      .ConfigureAwait(false);
    return inserted == 1;
  }
}
