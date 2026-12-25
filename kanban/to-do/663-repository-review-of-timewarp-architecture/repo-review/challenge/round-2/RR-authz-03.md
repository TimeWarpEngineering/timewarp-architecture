# RR-authz-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-03 against the review standard, the finding, and the cited code. Reading those sources first.

The in-force claim is the drift-pass revision. I'll check that text against the role and link stores on master.

RR-authz-03 Uphold

The revised claim in `disposition-drift-1.md` matches the role and link stores on master. Two overlapping requests can both pass `FindAsync` before either `UpdateAsync` commits.

Roles. `EfRoleStore.UpdateAsync` (`ef-role-store-infrastructure.cs:95-100`) loads the row again and writes the caller's name, description, permissions, and agent scopes. `InMemoryRoleStore.UpdateAsync` (`in-memory-role-store-application.cs:89-90`) stores a full `Copy` of the caller. `UpdateRole` changes only the name and description (`update-role-handler-application.cs:34-35`). `SetRolePermissions` and `SetRoleAgentScopes` each change one collection. When the second save loads after the first commit, both handlers return success and the earlier field change is gone. `Role.Version` is a concurrency token (`PostgresDbContextModelSnapshot.cs:76-78`). `AggregateDbContext` increments the version of the row loaded inside `UpdateAsync`, so that check covers only the gap between that load and `SaveChanges`. If both EF loads happen before either commit, the second `SaveChanges` throws `DbUpdateConcurrencyException`. None of the three role handlers catch it.

Links on Postgres. `EfAgentHumanLinkStore.UpdateAsync` (`ef-agent-human-link-store-infrastructure.cs:83-110`) applies Approve, Deny, or Revoke only while the stored status still allows it. `ApproveAgentHumanLink` sets a grant on that same copy (`approve-agent-human-link-handler-application.cs:72-78`). After that save, Deny loads the approved row, matches no transition, and `ClearGrant` at line 100 removes the grant. The handler then returns the copy's status (`deny-agent-human-link-handler-application.cs:64-66`), which is Denied. A grant whose copy is still Approved, after Revoke has committed, does not enter lines 96-110, and `SetAgentHumanLinkGrant` still returns that grant (`set-agent-human-link-grant-handler-application.cs:81-91`). `AgentHumanLink.Version` is a concurrency token on the same snapshot (`PostgresDbContextModelSnapshot.cs:155-157`).

Links in memory. `FindAsync` returns the dictionary instance (`in-memory-agent-human-link-store-application.cs:22-23`). Approve and Deny change that instance before `UpdateAsync`.

Impact. A removed permission or agent scope can return, with both callers told the save worked. On Postgres, a human can be told a link is Denied, or that a grant is set, while the stored row is approved with no grant, or revoked. The window is one request long.

Remedy. The site-settings store already compares the caller's version with the stored version and translates `DbUpdateConcurrencyException` (`ef-site-settings-store-infrastructure.cs:74-107`). Its in-memory store does that compare under a lock and stores `Snapshot(EntityVersion.Next)` (`in-memory-site-settings-store.cs:52-68`). `Role` and `AgentHumanLink` are constructed with `base(id)` (`role.g.cs:17`, `agent-human-link.g.cs:22`), so a new instance starts at version 0. An EF read still carries the stored version: `Version` is mapped with property access (`role-entity-type-configuration.g.cs:54-55`). The in-memory role `Copy` rebuilds through `Role.Create` and drops that version, and the in-memory link store returns the live instance. Both need a snapshot that keeps the loaded version, and each save must store the next one. The role handlers and the approve, deny, revoke, and grant handlers do not catch `ConcurrencyConflictException` from these saves. Revoke catches it only around `PrincipalStore.UpdateCredentialAsync` (`revoke-agent-human-link-handler-application.cs:132-141`). Each of these saves has to return 409, as the site-settings handlers do.

No caller, test, or store method compares the version taken at `FindAsync` for a role or a link. The in-memory role Design says version is not tracked there. The saves still do what the revised claim says.

Recurrence stays one store-contract test that a stale copy is refused, for each store with and without Postgres.

Status: complete
ORACLE_RESULT: Done

Status: complete
