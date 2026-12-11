# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** branch `task/605-test-the-credit-pack-checkout-bearer-path-end-to` vs `master`, checked against `## Goal (implementer restatement)` and the original task.

## Summary

`credit-pack-checkout-tests.cs` is a real-host runfile. Each case registers a new agent key and an `identity:read` token, then drives the `metered-api-credit-pack` offer through checkout. The neutral route uses quantity 2 and asserts `totalMinor` 200, a 402 with `PAYMENT-REQUIRED` whose challenge contains the complete path and `2.00`, zero facilitator calls, and an unchanged ledger. After the mock settles, `creditsGranted` is `2 *` the catalog unit credit and the ledger rise equals that amount. A second complete is 409, the settle count stays 1, and the balance does not move. A later GET of the same session reports the same `creditsGranted`. UCP and ACP do the same story at quantity 1, reading `order.credits_granted`. The refusal case arms the mock to settle first: a forged bearer on `api/checkout` and a missing bearer on UCP and ACP are each 401 `agent_bearer_required`, and verify and settle stay at 0. The neutral missing-bearer case is unchanged in `agentic-checkout-tests.cs` (`Credit_Pack_Should_Need_An_Agent_Bearer_Before_Any_Charge`).

`CheckoutService.CompleteAsync` asks for an agent principal before `PayAsync` when a frozen line has credit, and `SettleAsync` calls `SettlementFundingService.ApplyAsync` only then and sets `creditsApplied` from that same total. `CheckoutLine.CreditAmount` is the catalog unit times quantity. The UCP and ACP complete handlers read the payment token from the same `payment_data` shapes the existing checkout tests send. The mock moved into `agentic-checkout-world-tests.cs` and both runfiles `#:include` it. The new runfile is 365 lines, under the 500-line cap, and the runfile mode is `100755`. No production code changed.

The restatement asks for both adapters and a forged bearer. The task asks for the neutral route and at least one adapter, and for a missing bearer. That mismatch is a misread under `## Learnings`. The tests cover the task and the extra cases. It is not a finding.

`## Results` and `### How to validate` name `./bin/dev build` (0 errors, 0 warnings) and the targeted run of both runfiles (4/4 and 10/10), and they name the mutation: with `ApplyAsync` skipped, the three credit-once tests failed on `ledger rise must equal the session's credits granted` and the refusal case passed. That failure is what the assertions do when the session still reports the pack credit and the ledger does not move. Build, test, and audit were not re-run.

## Issues

No issues.
