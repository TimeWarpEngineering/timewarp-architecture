# Stop anonymous checkouts from blocking checkout for everyone

## Description

Anyone can create checkout sessions without signing in. The site holds at most 1,000, and a cancelled or completed session keeps its place until a day after it would have expired. One client can create and cancel 1,000 sessions and block checkout for everyone for about a day. The checkout routes also have no rate limit.

Findings: RR-payment-06, from the repository review in task 663.

## Propagation

likely

## Evidence

The cited code was read on master on 2026-12-25. Nothing has been reproduced by running it.

- `source/container-apps/web/features/agentic-checkout/checkout-session-store-application.cs:30-66` counts every held session against the limit and keeps finished ones for a day after expiry.
- `IsPaymentChallengeRoute` in `abuse-rate-limiting-module-server.cs:64-67` lists only the tip and metered routes. Every other payment path has no limit.
- The neutral, UCP and ACP routes all accept anonymous create, cancel and complete calls, and share the one store.
- Filling the store does not need `CheckoutOptions.Enabled`. The shipped `tip` offer is always available.

Read first, in `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-payment-06.md`. They correct the original claims and list the counterexamples already ruled out.

## Requirements

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Finished sessions do not count against the limit for open ones. They get their own bound, which drops the oldest first, so memory stays limited and an agent can still read a recent receipt.
- Create, cancel and complete are rate limited on the neutral, UCP and ACP routes. Declare the limit where the route is declared, because the complete and cancel paths contain a session id and an exact path cannot match them.
- One client that reaches its limit does not stop another client from checking out.

## Checklist

- [ ] Reproduce each finding and record the result.
- [ ] Test: create and cancel up to the limit, then create once more. It succeeds.
- [ ] Test: the oldest finished session is dropped at its bound, and a recent receipt can still be read.
- [ ] Test the rate limit on each of the three route families, including complete with a session id in the path.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- Do not send load to a deployed site to reproduce this. Use a test host with a small limit.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
