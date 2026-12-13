#region Purpose
// Port for principal-keyed credit balances: credit on settle, debit on metered use, query balance.
#endregion

#region Design
// Economic limiter for agents. Bound to TimeWarp.Identity.PrincipalId — no human
// required. Credit application is idempotent by receipt id so facilitator settle retries do not
// double-fund. Debit fails closed on insufficient balance (no silent negative). Debit is
// idempotent by operation id: a second debit with an id already applied debits nothing and
// returns the current balance; a debit that failed for insufficient credit does not use up its id. This package ships
// InMemoryCreditLedger for demos, tests, and one process; the template's EfCreditLedger (postgres
// flag, task 608) is the durable ledger shared by every replica.
// Amounts are decimal major units of the account currency (typically USD for $ prices). Atomicity
// of multi-step host workflows (settle then credit) is the host's responsibility until a unit-of-work
// seam exists.
//
// Debit does NOT demote TrustTier: balance and tier are orthogonal. SettlementFunding
// promotes on successful settle; empty balance after DebitAsync leaves Funded/Established intact.
// GetBalanceAsync: Current balance for the principal (0 when never credited).
#endregion

namespace TimeWarp.X402;

public interface ICreditLedger
{
  Task<decimal> CreditAsync(
    PrincipalId principalId,
    decimal amount,
    string receiptId,
    CancellationToken cancellationToken = default);

  Task<decimal> DebitAsync(
    PrincipalId principalId,
    decimal amount,
    string? operationId = null,
    CancellationToken cancellationToken = default);

  Task<decimal> GetBalanceAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default);
}
