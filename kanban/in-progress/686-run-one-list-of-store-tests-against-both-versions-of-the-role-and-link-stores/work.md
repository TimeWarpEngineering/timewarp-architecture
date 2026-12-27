## Goal (implementer restatement)

- Run one list of store tests against both versions of the role and link stores
- Add shared case lists for `IRoleStore` and `IAgentHumanLinkStore`, in the shape of the account store's cases. Run each on the in-memory and the Postgres store.
- Cover add, find, update, remove, duplicates and missing rows, and every link status change.
- A test fails when a shared case is missing from either suite. Jaribu finds only static methods, so a forgotten wrapper is otherwise silent. Apply this to the account store's cases as well.
- Where the stores differ, make the in-memory store match the Postgres store if the difference is a plain fault, such as returning the live object.
- Do not add the rule that refuses a save based on an old copy. That is a separate change (RR-authz-03). List that difference in the results.
- Add the shared role and link cases and run them on both stores.
- Add the check for missing cases, and show that it fails when one wrapper is removed.
- Remove old tests that the shared cases now cover.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Session

- Task 686 · Codex implementer · uncapped
- Read RR-tests-07 and checked both interfaces. IAgentHumanLinkStore has no remove operation. Denial and revocation retain history and free the pair for a new request. IRoleStore covers physical removal.
- Kept database-only role checks for child-row cleanup, version advancement and invariant enforcement. The filtered-index tests still exercise the database directly.
- Shared case classes accept the store from each wrapper. The web infrastructure test project already references both implementations. Each EF case gets its own migrated database and disposes its context.
- The first builds caught TWA0023, TW0007 and an obsolete import after moving the role cases. Corrected the identifiers and imports.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T18:01:43Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 31d322e0-aee6-4939-9143-06a6c5857e90, max-turns 200, artifacts verdict.json — 2026-12-27T18:04:23Z

## Results

Six role cases and six agent-human link cases now run against both in-memory and Postgres stores. Jaribu tests check each backend for missing wrappers, including all 41 shared account cases. The in-memory link store copies inputs and results, enforces open-pair uniqueness on transfer, and shares the EF transition and grant logic. Delegation tests explicitly save changes and reload usage stamps.

RR-authz-03 remains separate. Neither store rejects a save based on the caller's old copy. EF can detect overlapping tracked writes through row versions. The in-memory role store does not track versions.

### How to validate

- Smoke with `./bin/dev build`. Passed with 0 warnings and 0 errors.
- Expect the coverage check to fail if a wrapper disappears. Removed the in-memory `Missing_link_is_absent_and_cannot_be_updated` wrapper, compiled the infrastructure project and ran `./bin/dev test --no-build tests/container-apps/web/web-infrastructure-tests/in-memory-web-store-contract-tests.cs --filter-method All_cases_have_wrappers`. The link check named exactly that missing method and the role check passed. Restored the wrapper before the clean build.
- Run `./bin/dev test --no-build` once with the following files. Expect both backends to pass each case and the handlers to observe persisted snapshots. All 37 class and runfile selections passed, 0 failed. The first five files use project registration without a standalone JARIBU_MULTI guard.
  - `tests/container-apps/web/web-infrastructure-tests/in-memory-web-store-contract-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/ef-web-store-contract-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/ef-role-store-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-store-contract-tests.cs` passed.
  - `tests/libraries/timewarp-identity-tests/in-memory-principal-store-contract-tests.cs` passed.
  - `source/container-apps/web/features/admin/roles/in-memory-role-store-tests.cs` passed.
  - `source/container-apps/web/features/agent-links/agent-human-link-tests.cs` passed.
  - `source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs` passed.
  - `source/container-apps/web/features/agent-links/revoke-agent-human-link/revoke-agent-human-link-tests.cs` passed.
  - `source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-tests.cs` passed.
- The shared helpers `role-store-cases.cs`, `agent-human-link-store-cases.cs` and `store-contract-coverage.cs` have no standalone registration. The wrapper files exercise them.
- `ganda repo audit --fix` passed with 50 checks passed, 0 failed and one written-paths warning for 42 unmatched paths.

## Review

- Round 1: Blocked — open M1, M2, M3
