#region Purpose
// EF ICreditLedger: principal-keyed prepaid credit balances, applied receipts, and applied debits in Postgres, shared by every replica and kept across restarts.
#endregion

#region Design
// Task 608. Same rules as InMemoryCreditLedger: a receipt id credits once (globally), a debit
// never takes a balance below zero (InsufficientCreditException, balance untouched), a debit
// operation id debits once, and a principal never credited reads zero. Each ledger mutation is one SQL
// statement inside the account guard transaction. A late credit follows the locked successor.
//   - CreditAsync: a CTE inserts the receipt with ON CONFLICT ("ReceiptId") DO NOTHING and feeds
//     the inserted row to an upsert of the balance (INSERT ... ON CONFLICT ("PrincipalId") DO
//     UPDATE SET "Balance" = "Balance" + amount). A replayed receipt inserts nothing, so the
//     upsert sees no row and returns nothing; the ledger then reads and returns the current
//     balance, as the in-memory ledger does. Two concurrent first credits for one principal are
//     settled by the upsert; two concurrent credits with one receipt id are settled by the
//     receipt key (the second waits for the first and then does nothing).
//   - DebitAsync: a CTE runs a conditional update, UPDATE ... SET "Balance" = "Balance" - amount
//     WHERE "PrincipalId" = id AND "Balance" >= amount AND no credit_debits row has this operation
//     id, and feeds the updated row to an insert of the debit (credit_debits, keyed by operation
//     id). So the debit row exists exactly when the balance moved, and a debit that was too large
//     leaves no row behind to block a later attempt with the same key. Postgres takes the row lock
//     and re-checks the balance condition on the latest row version under READ COMMITTED, so
//     concurrent debits serialize on the row and one that would go negative matches nothing.
//     No row back means: the operation id was already applied (return the current balance, the
//     same answer a replayed credit gets), or insufficient credit (or no balance row, which is
//     zero). Two concurrent debits with one operation id both pass the snapshot's NOT EXISTS; the
//     second waits on the balance row, then fails the operation key with a unique violation,
//     which rolls its statement back and is read as already applied. Chosen over a row-version
//     retry loop because it needs no retry and no read-modify-write in the app. The CHECK
//     constraint on the table (Balance >= 0) is a second belt.
// The SQL is SqlQueryRaw with positional parameters ({0}..), never concatenated input.
// Retry: PostgresRetryPolicy can replay a statement after a dropped connection, with the same
// parameter values. A replayed credit is a no-op by receipt id. A replayed debit is a no-op by
// operation id. A debit with no operation id gets one minted here for this call, so the replay of
// that call is covered too; a caller that retries a whole request supplies its own key.
// Scoped: depends on the scoped PostgresDbContext. PostgresDbModule registers it in place of the
// singleton InMemoryCreditLedger when a connection string is present.
// DebitAsync does not pass a merge redirect, so a debit of a retired principal throws
// MergedAccountException. CreditAsync follows the successor. A fiat clawback resolves the
// survivor first (task 727). Both methods commit on their own unless the caller already
// opened PostgresDbContext.Database.CurrentTransaction. A clawback that also writes a
// shortfall has to open that transaction itself.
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

    decimal balance = 0;
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, principalId,
      async () => balance = await CreditUnderLockAsync(principalId, amount, receiptId, cancellationToken).ConfigureAwait(false),
      cancellationToken, redirect: async successorPrincipalId =>
      {
        PrincipalId survivingPrincipalId = (await PrincipalWriteGuard
          .ResolveSuccessorsAsync(PostgresDbContext, [successorPrincipalId], cancellationToken).ConfigureAwait(false))[successorPrincipalId];
        balance = await CreditAsync(survivingPrincipalId, amount, receiptId, cancellationToken).ConfigureAwait(false);
      }).ConfigureAwait(false);
    return balance;
  }

  private async Task<decimal> CreditUnderLockAsync(
    PrincipalId principalId, decimal amount, string receiptId, CancellationToken cancellationToken)
  {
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

    string operation = string.IsNullOrWhiteSpace(operationId)
      ? "debit:" + Guid.NewGuid().ToString("N")
      : operationId;
    return await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, principalId,
      () => DebitUnderLockAsync(principalId, amount, operation, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task<decimal> DebitUnderLockAsync(
    PrincipalId principalId, decimal amount, string operation, CancellationToken cancellationToken)
  {
    Guid principal = principalId.Value;
    DateTimeOffset now = TimeProvider.GetUtcNow().ToUniversalTime();
    IDbContextTransaction dbContextTransaction = PostgresDbContext.Database.CurrentTransaction!;
    await dbContextTransaction.CreateSavepointAsync("before_debit", cancellationToken).ConfigureAwait(false);
    List<decimal> balances;
    try
    {
      balances = await PostgresDbContext.Database
        .SqlQueryRaw<decimal>(
          """
          WITH "Debited" AS (
            UPDATE payments.credit_balances AS "CreditBalance"
            SET "Balance" = "CreditBalance"."Balance" - {0}, "UpdatedAt" = {1}
            WHERE "CreditBalance"."PrincipalId" = {2}
              AND "CreditBalance"."Balance" >= {0}
              AND NOT EXISTS (SELECT 1 FROM payments.credit_debits WHERE "OperationId" = {3})
            RETURNING "CreditBalance"."PrincipalId", "CreditBalance"."Balance"
          ), "Debit" AS (
            INSERT INTO payments.credit_debits ("OperationId", "PrincipalId", "Amount", "DebitedAt")
            SELECT {3}, "PrincipalId", {0}, {1} FROM "Debited"
          )
          SELECT "Balance" AS "Value" FROM "Debited"
          """,
          amount,
          now,
          principal,
          operation)
        .ToListAsync(cancellationToken)
        .ConfigureAwait(false);
    }
    catch (Npgsql.PostgresException postgresException)
      when (postgresException.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation)
    {
      await dbContextTransaction.RollbackToSavepointAsync("before_debit", cancellationToken).ConfigureAwait(false);
      return await GetBalanceAsync(principalId, cancellationToken).ConfigureAwait(false);
    }

    if (balances.Count == 1)
    {
      return balances[0];
    }

    bool applied = await PostgresDbContext.CreditDebitsDbSet
      .AsNoTracking()
      .AnyAsync(creditDebit => creditDebit.OperationId == operation, cancellationToken)
      .ConfigureAwait(false);
    decimal available = await GetBalanceAsync(principalId, cancellationToken).ConfigureAwait(false);
    return applied
      ? available
      : throw new InsufficientCreditException(principalId, amount, available);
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
