# Delete unused code from the payment library

## Description

`TimeWarp.402` holds branches that can never run and overloads that only tests call. Removing them first keeps the payment fixes that follow small.

Findings: RR-payment-13, from the repository review in task 663 (candidate T6).

## Propagation

template-only

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `source/libraries/timewarp-402/funding/settlement-funding-service.cs:101-104` compares trust tiers after lines 91-94 have already returned for every value it could match.
- The last `catch` in the same method reads the principal again and returns false on both branches. The `return false` after the loop cannot be reached.
- `source/libraries/timewarp-402/gate/payment-gate.cs:58-66` has two short constructors, and `:75-79` has an `EvaluateAsync` that takes a string. Only `tests/libraries/timewarp-402-tests/` uses them.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-payment-13.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- Delete the dead tier check, the second read, and the unreachable return. Behavior stays the same.
- Delete the two short constructors and the string overload. Move their tests to the full constructor and `PaymentCredentials`.
- Keep `IFacilitatorClient.GetSupportedAsync`. Nothing calls it today, but open task 646 plans to use it.

## Checklist

- [ ] Delete the listed code and move the tests.
- [ ] Confirm that `GetSupportedAsync` and its test are unchanged.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

The two constructors and the overload are public API of a beta package, so removing them is allowed. Name them in the results for the release notes.

## Session

- Created: 3343454 (2026-12-25)
