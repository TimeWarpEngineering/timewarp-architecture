#region Purpose
// EF ICreditLedger: principal-keyed prepaid credit balances and applied receipts in Postgres, shared by every replica and kept across restarts.
#endregion

#region Design
// Task 608. Same rules as InMemoryCreditLedger: a receipt id credits once (globally), a debit
// never takes a balance below zero (InsufficientCreditException, balance untouched), and a
// principal never credited reads zero. Each write is one SQL statement, so it is atomic without
// an explicit transaction:
//   - CreditAsync: a CTE inserts the receipt with ON CONFLICT ("ReceiptId") DO NOTHING and feeds
//     the inserted row to an upsert of the balance (INSERT ... ON CONFLICT ("PrincipalId") DO
//     UPDATE SET "Balance" = "Balance" + amount). A replayed receipt inserts nothing, so the
//     upsert sees no row and returns nothing; the ledger then reads and returns the current
//     balance, as the in-memory ledger does. Two concurrent first credits for one principal are
//     settled by the upsert; two concurrent credits with one receipt id are settled by the
//     receipt key (the second waits for the first and then does nothing).
//   - DebitAsync: a conditional update, UPDATE ... SET "Balance" = "Balance" - amount WHERE
//     "PrincipalId" = id AND "Balance" >= amount RETURNING "Balance". Postgres takes the row lock
//     and re-checks the WHERE on the latest row version under READ COMMITTED, so concurrent debits
//     serialize on the row and one that would go negative matches nothing. No row means
//     insufficient credit (or no balance row, which is zero). Chosen over a row-version retry loop
//     because it needs no retry and no read-modify-write in the app. The CHECK constraint on the
//     table (Balance >= 0) is a second belt.
// The SQL is SqlQueryRaw with positional parameters ({0}..), never concatenated input.
// operationId is accepted and not stored, matching the in-memory ledger.
// Retry: PostgresRetryPolicy can replay a statement after a dropped connection. A replayed credit
// is a no-op by receipt id. A replayed debit whose first attempt committed debits twice; that is
// the cost of a debit with no operation key, and the in-memory ledger has no better answer.
// Scoped: depends on the scoped PostgresDbContext. PostgresDbModule registers it in place of the
// singleton InMemoryCreditLedger when a connection string is present.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class EfCreditLedger : ICreditLedger
{
  private readonly PostgresDbContext PostgresDbContext;
  private readonly TimeProvider TimeProvider;

  public EfCreditLedger(PostgresDbContext postgresDbContext, TimeProvider timeProvider)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
    TimeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
  }

  public async Task<decimal> CreditAsync(
    PrincipalId principalId,
    decimal amount,
    string receiptId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ArgumentException.ThrowIfNullOrWhiteSpace(receiptId);
    if (amount <= 0)
    {
      throw new ArgumentOutOfRangeException(nameof(amount), amount, "Credit amount must be positive.");
    }

    if (principalId.IsEmpty)
    {
      throw new ArgumentException("PrincipalId must not be empty.", nameof(principalId));
    }

    Guid principal = principalId.Value;
    DateTimeOffset now = TimeProvider.GetUtcNow().ToUniversalTime();
    List<decimal> balances = await PostgresDbContext.Database
      .SqlQueryRaw<decimal>(
        """
        WITH "Receipt" AS (
          INSERT INTO payments.credit_receipts ("ReceiptId", "PrincipalId", "Amount", "CreditedAt")
          VALUES ({0}, {1}, {2}, {3})
          ON CONFLICT ("ReceiptId") DO NOTHING
          RETURNING "PrincipalId", "Amount", "CreditedAt"
        )
        INSERT INTO payments.credit_balances AS "CreditBalance" ("PrincipalId", "Balance", "UpdatedAt")
        SELECT "PrincipalId", "Amount", "CreditedAt" FROM "Receipt"
        ON CONFLICT ("PrincipalId") DO UPDATE
          SET "Balance" = "CreditBalance"."Balance" + EXCLUDED."Balance", "UpdatedAt" = EXCLUDED."UpdatedAt"
        RETURNING "CreditBalance"."Balance" AS "Value"
        """,
        receiptId,
        principal,
        amount,
        now)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
    return balances.Count == 1
      ? balances[0]
      : await GetBalanceAsync(principalId, cancellationToken).ConfigureAwait(false);
  }

  public async Task<decimal> DebitAsync(
    PrincipalId principalId,
    decimal amount,
    string? operationId = null,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    if (amount <= 0)
    {
      throw new ArgumentOutOfRangeException(nameof(amount), amount, "Debit amount must be positive.");
    }

    if (principalId.IsEmpty)
    {
      throw new ArgumentException("PrincipalId must not be empty.", nameof(principalId));
    }

    Guid principal = principalId.Value;
    DateTimeOffset now = TimeProvider.GetUtcNow().ToUniversalTime();
    List<decimal> balances = await PostgresDbContext.Database
      .SqlQueryRaw<decimal>(
        """
        UPDATE payments.credit_balances
        SET "Balance" = "Balance" - {0}, "UpdatedAt" = {1}
        WHERE "PrincipalId" = {2} AND "Balance" >= {0}
        RETURNING "Balance" AS "Value"
        """,
        amount,
        now,
        principal)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
    if (balances.Count == 1)
    {
      return balances[0];
    }

    decimal available = await GetBalanceAsync(principalId, cancellationToken).ConfigureAwait(false);
    throw new InsufficientCreditException(principalId, amount, available);
  }

  public async Task<decimal> GetBalanceAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    decimal? balance = await PostgresDbContext.CreditBalancesDbSet
      .AsNoTracking()
      .Where(creditBalance => creditBalance.PrincipalId == principalId)
      .Select(static creditBalance => (decimal?)creditBalance.Balance)
      .FirstOrDefaultAsync(cancellationToken)
      .ConfigureAwait(false);
    return balance ?? 0m;
  }
}
