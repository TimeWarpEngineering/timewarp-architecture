# RR-tests-07 by grok-4.7 (reviewer-grok)

I'll judge RR-tests-07 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims only the principal store is tested on both implementations. I'll check that claim against the store tests and RR-authz-03.

RR-tests-07 Uphold

The principal store is the only store with one shared case list run on both implementations. The base in `tests/common/timewarp-testing/principal-store-contract-tests/` has 40 `public async Task` cases. `in-memory-principal-store-contract-tests.cs` and `ef-principal-store-contract-tests.cs` each re-export those same 40 names. No other shared contract suite exists under `tests/common/timewarp-testing/`.

The other dual stores have separate tests, or none. `EfAgentHumanLinkStore` is not named by any test. `agent-human-link-open-index-tests.cs:81` inserts through `AgentHumanLinksDbSet`. `EfRoleStore` is named only in `ef-role-store-tests.cs`, `EfProfileStore` only in `profile-postgres-persistence-tests.cs`, and `EfPrincipalAgentScopeStore` only in `ef-principal-role-store-tests.cs`. Credit ledger, payment reference, site settings, profile, and principal role follow the same split: an in-memory suite and a Postgres suite, not one case list. `postgres-db-module-server.cs` registers the EF stores when Postgres is connected, including `IAgentHumanLinkStore` at line 134 and `ICreditLedger` at line 146. Handler tests such as `revoke-agent-human-link-tests.cs` and `set-role-permissions-tests.cs` construct the in-memory stores.

Trigger holds. On links, `FindAsync` returns the live dictionary instance (`in-memory-agent-human-link-store-application.cs:19-23`) and `UpdateAsync` stores that instance (`:64-76`). The EF store reads with `AsNoTracking` and replays only Pending to Approved, Pending to Denied, or Approved to Revoked, then copies or clears the grant (`ef-agent-human-link-store-infrastructure.cs:31-33`, `:83-110`). `DenyAgentHumanLink` returns the copy's status after `UpdateAsync` (`deny-agent-human-link-handler-application.cs:64-66`). After Approve has committed, a Deny that already passed the Pending check leaves the row Approved, clears the grant, and answers Denied. The in-memory handler sees the live Approved row and returns NotPending. On roles, both updates write the caller's name, permissions, and scopes with no version compare (`ef-role-store-infrastructure.cs:95-98`, `in-memory-role-store-application.cs:89-90`). The in-memory Design states that version is not tracked. Two saves that load one version can throw `DbUpdateConcurrencyException` on EF and succeed in memory. That is the RR-authz-03 split.

Impact holds. An in-memory handler test of that Deny, or of two overlapping role saves both succeeding, stays green on behavior the database store does not have.

The remedy matches the existing shape: abstract cases, a factory, and the static wrappers Jaribu discovers (`in-memory-principal-store-contract-tests.cs:6-9`). Link and role are the produced gaps. The credit ledger already has separate tests on both sides, so a shared list there stops a new case from landing on only one. Nothing compares the wrapper names today, so a missing re-export fails no test. A name comparison, or generating the wrappers, closes that.

No counterexample removes the gap. Separate suites for credit, payment, site settings, profile, and roles are the "separate tests" the finding already records. The Playwright grant test resolves `IAgentHumanLinkStore` and calls `AddAsync`. It does not name `EfAgentHumanLinkStore` and does not assert the replay.

ORACLE_RESULT: Done

Status: complete
