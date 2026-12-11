# Test the credit-pack checkout bearer path end to end

## Description

Task 575-008 added agentic checkout (`CheckoutService`, six `api/checkout/...` contracts, UCP and ACP adapters). Its Results name a gap: no test covers the bearer path, where a credit-pack line is completed with an agent bearer token, the TimeWarp.402 `PaymentGate` settles, and the agent's credit ledger is credited.

## Requirements

- Integration test(s) that drive a credit-pack checkout end to end with an agent bearer: create, complete without payment (402 with `PAYMENT-REQUIRED`), complete with a settled payment signature, then assert the agent's ledger balance rose by the pack amount and the session records `CreditsGranted` equal to the credit applied.
- Cover the same path through at least one protocol adapter (UCP or ACP) as well as the neutral `api/checkout` route.
- Negative cases already specified by 575-008: no bearer gives 401 before any charge; a second complete does not credit twice.
- Use the existing payment test doubles; no live facilitator.

## Acceptance criteria

- [x] The new tests pass and fail if the ledger credit is removed from the settlement path.
- [x] `./bin/dev build` and the targeted `./bin/dev test` run are green.

## Goal (implementer restatement)

Prove with real-host integration tests that an agent can buy the metered-API credit pack through checkout and that the credit lands on its ledger exactly once. An agent registers a key and gets a bearer token. With that bearer it creates a credit-pack session, completes it unpaid (402 plus a `PAYMENT-REQUIRED` challenge, nothing charged, ledger unchanged), then completes it with a payment signature the mock facilitator settles. After that the agent's ledger balance has gone up by exactly the pack credit, and the completed session reports `CreditsGranted` equal to that rise. The same story runs through the neutral `api/checkout` route and through the UCP and ACP adapters. Negative cases: a complete with no bearer (or a bearer that does not authenticate) is 401 with zero facilitator calls; a second complete on a completed session is refused and does not credit again. Only the in-test mock facilitator is used.

Done when: the new tests pass, they fail when `SettlementFundingService.ApplyAsync` is removed from `CheckoutService.SettleAsync` (checked by a temporary mutation run), and `./bin/dev build` plus the targeted `./bin/dev test` run are green.

## Results

Adds real-host tests for the credit-pack checkout bearer path. The new runfile `credit-pack-checkout-tests.cs` registers a fresh agent per case (a real agent-key registration and an `identity:read` token), then drives a credit-pack cart through the neutral `api/checkout` route, the UCP adapter, and the ACP adapter. Each case covers create, an unpaid complete (402 with `PAYMENT-REQUIRED`, no facilitator call, ledger unchanged), and a complete with a payment signature the mock facilitator settles. It then asserts the agent's ledger rose by exactly the pack credit and that the session reports the same amount (`creditsGranted` on the neutral view, `order.credits_granted` on UCP and ACP). A second complete is 409, the settle count stays at 1, and the balance does not move. A fourth case arms the mock to settle and proves that a forged bearer on the neutral route, and a missing bearer on UCP and ACP, each get 401 `agent_bearer_required` with zero facilitator calls. The neutral no-bearer case already existed in `agentic-checkout-tests.cs`. The existing `CheckoutMockFacilitatorClient` moved from `agentic-checkout-tests.cs` into a new support file, `agentic-checkout-world-tests.cs`, pulled in by both runfiles with `#:include`, so both runfiles use the same payment double. That file also holds `CheckoutAgentKey`, the P-256 signing key. The support file uses fully-qualified names and has no using directives, so it needs no TW0007 exclusion, and it uses a file-scoped namespace to satisfy IDE0161 in the standalone compile. The bearer cases had to go in a new runfile because adding them to `agentic-checkout-tests.cs` took it to 746 lines, over the 500-line TWA0038 cap. No production code changed.

Mutation check (acceptance criterion 1): `CheckoutService.SettleAsync` was edited temporarily so `SettlementFundingService.ApplyAsync` never runs (wrapped in `if (cancellationToken.IsCancellationRequested)`). In that run, `./bin/dev test source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs` failed 3 of 4: all three bearer cases failed on `ledger rise must equal the session's credits granted`, and the refusal case passed. The production file was then restored byte for byte (`git status` clean for it).

Gates (final tree):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`: PASS overall.
  - `credit-pack-checkout-tests.cs`: passed, 4/4.
  - `agentic-checkout-tests.cs`: passed, 10/10.
  - `agentic-checkout-world-tests.cs` is a support file with no tests. Both runfiles above compile it, and `web-jaribu-tests` compiles it in the `./bin/dev build` run.
- `./bin/dev deps check`: not run, because no package reference changed.
- `dev template-smoke`: not run, because it is not an oracle gate here. CI's PR job smokes the default variant. The new runfile uses the same `#if(api)` / `//-:cnd:noEmit` shape as `agentic-checkout-tests.cs`.

### How to validate

Smoke: `./bin/dev test source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`

Expect: both runfiles pass. `CreditPackCheckout_Given_` runs 4 tests: Neutral_Route_, Ucp_Adapter_, and Acp_Adapter_With_Agent_Bearer_Should_Credit_The_Ledger_Once, plus Credit_Pack_Should_Refuse_A_Missing_Or_Forged_Bearer. `AgenticCheckout_Given_` runs its 10 tests unchanged.

Mutation: in `checkout-service-application.cs`, guard the `SettlementFundingService.ApplyAsync` line in `SettleAsync` so it never runs, then rerun `credit-pack-checkout-tests.cs`. Expect the three `..._Should_Credit_The_Ledger_Once` tests to fail on the ledger-rise assertion. Revert afterwards.

Not in scope: a live x402 facilitator. `./bin/dev deps check` (no package reference changed). `dev template-smoke` (the new runfile uses the same `#if(api)` shape as `agentic-checkout-tests.cs`; PR CI smokes the default variant).

### Evidence boundaries

- **Proved:** none.
- **Trusted assumptions:** `CheckoutMockFacilitatorClient` settles only after `Settle()` and does not call a live facilitator. `HostGraphFactory` serves the production checkout routes. An `identity:read` agent token authenticates the agent-token scheme. A new scope's `ICreditLedger.GetBalanceAsync` sees a credit committed by `SettlementFundingService.ApplyAsync`.
- **Empirical checks:** recorded `./bin/dev build` (0 errors, 0 warnings). Recorded `./bin/dev test` of `credit-pack-checkout-tests.cs` and `agentic-checkout-tests.cs` (4/4 and 10/10). Recorded mutation: `ApplyAsync` skipped in `CheckoutService.SettleAsync`; the three credit-once tests failed on `ledger rise must equal the session's credits granted`, and the refusal case passed. The production file was restored. Review read the diff and those Results and did not re-run the gates.
- **Out of scope:** a live x402 facilitator. `./bin/dev deps check`. `dev template-smoke`.

### Review

Round 1, effort 2, roster general. Counts: bug 0, suggestion 0, nit 0 (open 0). Disposition: clean. No wontfix and no escalation. The restatement requires both protocol adapters and a forged bearer; the task requires the neutral route, at least one adapter, and a missing bearer. That misread is under `## Learnings` and is not an open finding. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Build, test, and audit were not re-run; they stay with the recorded Results, the host audit node, and CI.

## Learnings

- Misread: the task says cover the credit-pack bearer path on `api/checkout` and at least one of UCP or ACP, and that a complete with no bearer is 401 before any charge. `## Goal (implementer restatement)` requires that path on the neutral route and on both adapters, and it treats a bearer that does not authenticate as the same 401. The tests follow the restatement. The neutral missing-bearer case remains in `agentic-checkout-tests.cs`. The extra UCP and ACP cases and the forged bearer still satisfy the task. No product change from review.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d0228542-381f-4d08-b7bf-0109a44fb31a, max-turns 500, Done — 2026-12-11T23:10:00Z
- Review oracle: Grok 4.7, headless ganda task work, print mode, effort 2, roster general, round 1, clean (2026-12-12). No vendor session id was on the prompt.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2675e-eb9d-7ba1-b00f-aa658a9ae403, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-11T23:13:38Z

## Review

- Round 1: Done
