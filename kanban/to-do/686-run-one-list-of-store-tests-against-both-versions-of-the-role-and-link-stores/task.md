# Run one list of store tests against both versions of the role and link stores

## Description

Roles and agent links each have an in-memory store and a Postgres store, with separate tests or none. The two versions already behave differently, so a test on the in-memory store can pass on behavior the real store does not have. The account store shows the pattern to follow: one list of cases, run on both.

Findings: RR-tests-07, from the repository review in task 663 (candidate T2).

## Propagation

likely

## Depends on

- 685

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- The shared cases in `tests/common/timewarp-testing/principal-store-contract-tests/` run on both account stores. No other store has this.
- No test names `EfAgentHumanLinkStore`. `tests/container-apps/web/web-infrastructure-tests/agent-human-link-open-index-tests.cs:81` writes through the `DbSet` instead.
- Links: `source/container-apps/web/features/agent-links/in-memory-agent-human-link-store-application.cs:19` returns the stored object itself. The Postgres store returns a copy and replays only some status changes.
- Roles: `source/container-apps/web/features/admin/roles/in-memory-role-store-application.cs` does not track a version. The Postgres store does.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-tests-07.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- Add shared case lists for `IRoleStore` and `IAgentHumanLinkStore`, in the shape of the account store's cases. Run each on the in-memory and the Postgres store.
- Cover add, find, update, remove, duplicates and missing rows, and every link status change.
- A test fails when a shared case is missing from either suite. Jaribu finds only static methods, so a forgotten wrapper is otherwise silent. Apply this to the account store's cases as well.
- Where the stores differ, make the in-memory store match the Postgres store if the difference is a plain fault, such as returning the live object.
- Do not add the rule that refuses a save based on an old copy. That is a separate change (RR-authz-03). List that difference in the results.

## Checklist

- [ ] Add the shared role and link cases and run them on both stores.
- [ ] Add the check for missing cases, and show that it fails when one wrapper is removed.
- [ ] Remove old tests that the shared cases now cover.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

The credit ledger, payment reference, profile and settings stores have separate suites. They are outside this task.

## Session

- Created: 3392414 (2026-12-25)
