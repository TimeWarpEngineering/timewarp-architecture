# RR-authz-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-03 against the review standard, the finding's evidence, and the cited code.

The finding is open and was revised once. I'll read that claim and the cited store code next.

The revised claim is the one to test. I'll read the role and link stores and the handlers that save them.

RR-authz-03 Revise

Corrected claim: Violation. A stale role or link save writes another request's change back, or reports a result the row does not have.

Trigger (produced). Two requests overlap between `FindAsync` and the reload inside `UpdateAsync`.

Roles. `EfRoleStore.UpdateAsync` (`ef-role-store-infrastructure.cs:95-98`) and `InMemoryRoleStore.UpdateAsync` (`in-memory-role-store-application.cs:89-90`) write the caller's name, permissions, and scopes onto the row loaded at save time. Neither compares `Role.Version`. `UpdateRole` changes only the name and description (`update-role-handler-application.cs:34-35`); `SetRolePermissions` and `SetRoleAgentScopes` change one collection each. Each save still writes the other fields from the earlier read. When the second `UpdateAsync` loads after the first commit, both callers succeed and the earlier field change is gone. When both EF loads happen before either `SaveChanges`, the second save throws `DbUpdateConcurrencyException`. The role handlers do not catch it.

Links. `EfAgentHumanLinkStore.UpdateAsync` (`ef-agent-human-link-store-infrastructure.cs:83-110`) applies Approve, Deny, or Revoke only while the stored status still allows it, then saves. The handlers return the copy they already changed (`deny-agent-human-link-handler-application.cs:64-66`, `set-agent-human-link-grant-handler-application.cs:81-91`). After Approve has committed, Deny leaves the row Approved, `ClearGrant` at line 100 removes the grant Approve stored, and the response status is Denied. After Revoke has committed, a grant update does not enter lines 96-110, and the response still returns that grant.

In-memory links. `FindAsync` (`in-memory-agent-human-link-store-application.cs:19-23`) returns the dictionary instance. The success response above is the EF path. `Approve` or `Deny` changes that shared instance before `UpdateAsync`.

Impact. A removed permission or agent scope can return, with both callers told the save worked. A human can be told a link is Denied, or that a grant is set, while the stored row is approved with no grant, or revoked. The window is one request long.

Fix. Compare the copy's version with the stored version and throw `ConcurrencyConflictException`, as `EfSiteSettingsStore.UpdateAsync` does at lines 74-82, and translate `DbUpdateConcurrencyException` the same way. `UpdateRole`, `SetRolePermissions`, `SetRoleAgentScopes`, `ApproveAgentHumanLink`, `DenyAgentHumanLink`, `RevokeAgentHumanLink`, and `SetAgentHumanLinkGrant` do not catch it. Each has to return 409, as the site-settings handlers do. In-memory updates have to store a new instance at `EntityVersion.Next`. `Role.Create` (`role-domain.cs:58-66`) and both generated constructors (`role.g.cs:13-17`, `agent-human-link.g.cs:9-22`) call `base(id)`, so every new instance has version 0. `Role` and `AgentHumanLink` each need a snapshot that keeps the loaded version, as `SiteSettings.Snapshot` does. The in-memory link store has to return those snapshots. A version check on today's copies always sees 0, so it never refuses a stale write.

Recurrence. One store-contract test that a stale copy is refused, for each store with and without Postgres.

The revised re-verify holds on the EF replay, the silent link skip, and the role copy dropping version. Those paths match current master. `ClearGrant` is still line 100, and the deny and grant handlers still return the copy after `UpdateAsync`. No caller, test, or concurrency token compares the version from `FindAsync`. `AggregateVersionConvention` checks only the version of the row loaded inside `UpdateAsync`.

The remedy is short in two places. Returning link copies is not possible with the current constructor, and it would not carry a version. The role and link handlers do not already map `ConcurrencyConflictException` to 409. The in-memory role Design note that version is a Postgres concern records this gap. It does not compare versions.

Status: complete
