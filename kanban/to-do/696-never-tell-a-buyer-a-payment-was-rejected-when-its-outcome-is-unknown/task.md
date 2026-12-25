# Never tell a buyer a payment was rejected when its outcome is unknown

## Description

The x402 payment service (the facilitator) can fail or answer unclearly after a buyer has signed. If the answer to the settle call has no verdict, the buyer is told the payment was rejected and is asked for a valid one. The first payment may have gone through, so signing again can charge them twice. If the service is down or silent, the buyer gets a server error, after a wait of up to 100 seconds.

Findings: RR-payment-05, from the repository review in task 663.

## Propagation

likely

## Evidence

The cited code was read on master on 2026-12-25. Nothing has been reproduced by running it.

- `source/libraries/timewarp-402/facilitator/http-facilitator-client.cs:38-41` creates its own `HttpClient` without a timeout, so the 100-second default applies. The verify and settle sends catch nothing.
- The same file, lines 122-145, turns a settle reply with an empty or unreadable body into `Success = false`.
- `source/libraries/timewarp-402/gate/payment-gate.cs:175-190` reports every `Success = false` as a rejected payment.

Read first, in `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-payment-05.md`. They correct the original claims and list the counterexamples already ruled out.

## Requirements

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- A connection failure or timeout during verify returns a refusal on the existing 402 path. Nothing has been charged at that point.
- A settle call that throws, times out, or returns no readable verdict gives a separate "outcome unknown" result. The buyer is told to send the same signature again, not to sign a new payment.
- A readable `success: false` stays a rejection.
- The caller's own cancellation still propagates.
- Build the client with `IHttpClientFactory` and an explicit timeout. Choose the settle timeout for a settlement. The 10 seconds used for the EVM receipt lookup is not a guide.
- This covers tips, metered calls and checkout.

## Checklist

- [ ] Reproduce each finding and record the result.
- [ ] Client tests: the send throws, the send times out, the body is empty, the body is not JSON.
- [ ] Gate test: an unknown settle result never shows the "present a valid payment" text.
- [ ] Test that sending the same signature again after an unknown result does not credit twice.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- 684 changes the same lines of `payment-gate.cs` for the time between settling and crediting. Neither task needs the other first. The later one must keep the earlier one's behavior.
- 680 stops automatic retries of writes. A settle call must not be retried automatically with a new payment.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
