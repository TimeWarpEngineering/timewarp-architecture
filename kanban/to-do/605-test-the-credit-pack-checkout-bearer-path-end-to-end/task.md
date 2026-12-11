# Test the credit-pack checkout bearer path end to end

## Description

Task 575-008 added agentic checkout (`CheckoutService`, six `api/checkout/...` contracts, UCP and ACP adapters). Its Results name a gap: no test covers the bearer path, where a credit-pack line is completed with an agent bearer token, the TimeWarp.402 `PaymentGate` settles, and the agent's credit ledger is credited.

## Requirements

- Integration test(s) that drive a credit-pack checkout end to end with an agent bearer: create, complete without payment (402 with `PAYMENT-REQUIRED`), complete with a settled payment signature, then assert the agent's ledger balance rose by the pack amount and the session records `CreditsGranted` equal to the credit applied.
- Cover the same path through at least one protocol adapter (UCP or ACP) as well as the neutral `api/checkout` route.
- Negative cases already specified by 575-008: no bearer gives 401 before any charge; a second complete does not credit twice.
- Use the existing payment test doubles; no live facilitator.

## Acceptance criteria

- [ ] The new tests pass and fail if the ledger credit is removed from the settlement path.
- [ ] `./bin/dev build` and the targeted `./bin/dev test` run are green.
