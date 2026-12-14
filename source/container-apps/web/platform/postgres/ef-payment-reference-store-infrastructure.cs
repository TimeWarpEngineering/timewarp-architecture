#region Purpose
// EF IPaymentReferenceStore: the consume-once record of spent MPP references, shared by every replica through Postgres.
#endregion

#region Design
// Task 608. TryConsumeAsync is one INSERT ... ON CONFLICT ("Reference") DO NOTHING: a row
// inserted means this call spent the reference, none means a call (on this replica or any other)
// already had. The primary key does the check-and-record, so there is no lock and no
// read-then-write window. ON CONFLICT rather than catching the unique violation keeps a replay
// flood out of the EF error log and leaves the change tracker untouched. IsConsumedAsync is a
// read; MppRail uses it only as a cheap pre-check before the remote proof lookup, and the insert
// is still the authority. The method column is the replay key's prefix
// (ConsumedPaymentReference.MethodOf), so IPaymentReferenceStore keeps its one-argument shape and
// the published TimeWarp.402 package needs no change. The consumed time is the injected
// TimeProvider's UTC now (Npgsql writes timestamptz only from a zero offset). The SQL is
// SqlQueryRaw with positional parameters ({0}..{3}), never concatenated input, and is read with
// ToListAsync: a single-row operator would wrap it in a subquery, and Postgres allows a
// data-modifying WITH only at the top level.
// Scoped: depends on the scoped PostgresDbContext. PostgresDbModule registers it in place of the
// singleton InMemoryPaymentReferenceStore when a connection string is present.
// Retry (task 611): PostgresRetryPolicy may replay the statement after a dropped connection whose
// first attempt committed. Each call mints a ConsumeId before the SQL runs, outside the retry, and
// the insert writes it. The one statement answers true when its insert returned a row, or when the
// row already there carries this call's ConsumeId: that row is the first attempt's own spend, so
// the payer who paid is not refused. A row with another id (or null, from before the column) is a
// real replay and answers false. The outer SELECT reads the statement's snapshot, so it cannot
// see the CTE's own insert (hence the first EXISTS) but does see the first attempt, which
// committed before the retry began. Same pattern as EfCreditLedger.DebitAsync's operation id.
// A client that lost the HTTP reply and sends the credential again is a new call with a new id
// and still gets a refusal: that call already ran.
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
    var consumeId = ConsumeId.New();
    var consumedPaymentReference = ConsumedPaymentReference.Create(
      reference,
      consumeId,
      TimeProvider.GetUtcNow().ToUniversalTime());
    List<bool> spent = await PostgresDbContext.Database
      .SqlQueryRaw<bool>(
        """
        WITH "Inserted" AS (
          INSERT INTO payments.consumed_payment_references ("Reference", "Method", "ConsumeId", "ConsumedAt")
          VALUES ({0}, {1}, {2}, {3})
          ON CONFLICT ("Reference") DO NOTHING
          RETURNING 1
        )
        SELECT EXISTS (SELECT 1 FROM "Inserted")
          OR EXISTS (
            SELECT 1 FROM payments.consumed_payment_references
            WHERE "Reference" = {0} AND "ConsumeId" = {2}) AS "Value"
        """,
        consumedPaymentReference.Reference,
        consumedPaymentReference.Method,
        consumeId.Value,
        consumedPaymentReference.ConsumedAt)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
    return spent is [true];
  }
}
