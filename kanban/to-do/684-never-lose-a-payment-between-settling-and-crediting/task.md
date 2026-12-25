# Never lose a payment between settling and crediting

## Description

A buyer's payment is settled first and their credit is written afterwards, as a separate step. If the request is cancelled or the server stops in between, the buyer has paid and received nothing. Presenting the same payment again is refused as already used. This affects metered calls and checkout of credit packs. Tips grant no credit and are not affected.

A related fault is in the same code: two metered calls at the same moment, with credit for only one, make the second fail with a server error instead of asking for payment.

Findings: RR-payment-02 (candidate T10) and RR-payment-04, from the repository review in task 663.

## Propagation

likely

## Depends on

- 682
- 683

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `source/libraries/timewarp-402/gate/payment-gate.cs:184` settles with the request's cancellation token, so a disconnect can drop the result of a settlement that went through.
- `source/libraries/timewarp-402/mpp/mpp-rail.cs:202` and `source/libraries/timewarp-402/lightning/lightning-exact-scheme.cs:268` record the payment reference as spent before any credit is written.
- `source/libraries/timewarp-402/gate/metered-capability-gate.cs:135` and `source/container-apps/web/features/agentic-checkout/checkout-service-application.cs:240` write the credit later, with the same request token.
- The spent record holds the reference, method, consume id and time. It does not hold the account or the amount, so the credit cannot be finished later.
- RR-payment-04: `source/libraries/timewarp-402/gate/metered-capability-gate.cs:76-89` checks the balance and then debits it in a second step. When another call spends the credit in between, the debit throws and the caller gets a 500. The debit after a settled payment (lines 135-141) can fail the same way. This has not been reproduced. Read `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-payment-04.md`.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-payment-02.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- Once settling starts, stop observing the request's cancellation token until the credit is written.
- For MPP and Lightning, record the spent reference and the credit in one transaction. A failure leaves neither.
- Store what is needed to finish a credit: at least the account, the amount and the receipt id. When a reference was spent without a credit, presenting it again finishes that credit exactly once.
- Finish the credit only for the account the payment was recorded for. Any other account is refused as today.
- A reference that was already credited is still refused, and never credits twice.
- For a facilitator settlement, no local row exists if the server stops before the result arrives. Either close that window or state it in the Design region and the results as a known limit. Do not claim that it is covered.
- For RR-payment-04, debit first instead of checking first. Too little credit goes to the normal payment path: 402 when payment is ready, 503 when it is not. Never a 500.
- Write the credit and the debit of a call that was just paid for in one transaction, so another call cannot spend that credit.
- Correct the Design text in `i-credit-ledger.cs` and `consumed-payment-reference-domain.cs` that describes the old behavior.

## Checklist

- [ ] Store test on both implementations: fail the credit after the reference is spent, retry, and expect exactly one credit.
- [ ] Test a request cancelled during settlement, for the metered route and for checkout. The credit is still written.
- [ ] Test that another account cannot finish the credit, and that a credited reference is refused.
- [ ] Test two simultaneous presentations of one unfinished reference. Expect one credit.
- [ ] Reproduce RR-payment-04 first: credit for one call and two parallel calls. Expect one success and one payment request, and a balance that never goes below zero.
- [ ] Test a paid call beside a parallel debit. The payer gets what they paid for.
- [ ] If the table changes, add a migration with `dev db add-migration`. Do not edit the `Initial` migration.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- 696 changes how unclear settle answers are reported, in the same part of `payment-gate.cs`. Whichever comes later keeps the other's behavior.
- Keep the consume-id behavior from task 611: a database retry must still recognise its own row.
- Do not decide who may claim a public transfer (RR-payment-11). That is a separate question for the owner.
- Task 646 (Cardano) adds another settlement path and should come after this task.

## Session

- Created: 3373610 (2026-12-25)
