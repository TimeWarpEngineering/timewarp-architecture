# Disposition, drift pass 1

- Written by: claude-opus-5-6 / 6906b5cc-c7d5-418d-96a0-cdf12a64b56d, for all five rows
- Independence: this session did not raise, re-verify, or challenge any of these findings. It runs the same model as the
  sessions that raised and re-verified them. The challenger was grok-4.7, a different model.
- Snapshot: `drift-1.md`. The source checkout has moved from 6619b37dd to bc91c56f2 since the re-verification. The only changes
  are under `kanban/`, so the cited code is the same.
- Checked: the cited code was read again for each row, mainly where the challenger changed the claim. No build, test, or audit
  was run.
- File name: `disposition.md` does not exist yet, and the reference would put these rows there. A checkpoint would freeze that
  file and leave no place for the other findings, so the rows are here. When `disposition.md` is written, it should link to this
  file for these five IDs and not repeat them.

`W` means `source/container-apps/web`.

| Finding | Challenge | Verdict | In short |
|---------|-----------|---------|----------|
| RR-authz-03 | Revise | Revise | stale role and link saves; the fix is now specific to each store |
| RR-hosts-05 | Uphold | Accept | the chat hub states no access rule; the owner still picks open or closed |
| RR-hosts-06 | Uphold | Accept | empty 500 outside Development; add the handler outside Development only |
| RR-slices-11 | Revise | Escalate | split the settings row or keep it: a real choice, and the code's Design chose one row |
| RR-slices-13 | Refute | Reject | generated apps no longer receive the template's migrations |

### RR-authz-03

**Verdict: Revise.** Challenge: `challenge/drift-1/RR-authz-03.md` (Revise, grok-4.7).

Corrected finding: **Violation. Saving a role or a link from a stale copy undoes another change, or reports a result that was not
stored.**

- Location: `W/features/admin/roles/ef-role-store-infrastructure.cs:90-101`;
  `W/features/admin/roles/in-memory-role-store-application.cs:84-96,112-118`;
  `W/features/agent-links/ef-agent-human-link-store-infrastructure.cs:70-118`;
  `W/features/agent-links/in-memory-agent-human-link-store-application.cs:19-24,64-79`
- Trigger (produced): two requests for the same role or link overlap. Both read before either saves.
  - Roles: every save writes name, description, permissions, and agent scopes together. A rename can restore a permission or a
    scope that another administrator just removed. Both requests report success.
  - Roles, closer overlap: if both saves load the row before either commits, the second throws `DbUpdateConcurrencyException`.
    No role handler catches it, so the caller gets a 500.
  - Links on Postgres: the store skips a status change that no longer applies and says nothing. If Approve saves first, Deny
    leaves the link approved, removes its grant, and answers "Denied". A grant saved after a revoke is skipped and still
    reported as set.
  - Links in memory: `FindAsync` returns the live object, so other requests see a change before `UpdateAsync` runs.
- Impact: a removed permission or scope can come back unnoticed, and a human can be told the wrong state of an agent's link. The
  window is one request long.
- Fix:
  - EF stores: compare the caller's version with the stored one before applying the change. On a mismatch, throw
    `ConcurrencyConflictException`. Translate `DbUpdateConcurrencyException` the same way.
    `W/features/settings/ef-site-settings-store-infrastructure.cs:74-107` does both.
  - In-memory stores: both need copies that keep the version, and each save must store the next version. `Role` and
    `AgentHumanLink` have no way to do that today. `SiteSettings.Snapshot` is the model.
  - Handlers: `UpdateRole`, `SetRolePermissions`, `SetRoleAgentScopes`, and the approve, deny, revoke, and grant handlers for links
    must return 409 on that exception. None does so for these saves today.
- Recurrence: one store contract test, "an update from a stale copy is refused", run for each store with and without Postgres.
- Correction to the challenge: it says "A version check on today's copies always sees 0". That is true of the in-memory role
  store only. EF maps `Version` (`goldens/domain-model/roles/role-entity-type-configuration.g.cs:54`), so a copy read from
  Postgres carries the stored version. The EF check therefore needs no new snapshot method.

### RR-hosts-05

**Verdict: Accept.** Challenge: `challenge/drift-1/RR-hosts-05.md` (Uphold, grok-4.7).

- Accepted text: the re-verified claim in `reverify/1-opus-f3a38ecd-c59d-467b-9c0b-8ce5719f2108.md#RR-hosts-05`.
- Rationale: `ChatPage.razor.cs:15-17` requires `PermissionIds.DeveloperAccess`. The hub behind it is mapped at `program.cs:360`
  with no access rule, and `chat-hub-server.cs:16` has none either. No fallback policy exists. The caller supplies the sender's
  name, and the message goes to every connected client.
- Needed either way: a length rule, and a fixed error text in place of `exception.Message`.
- **Open decision for the owner: should the hub be closed or open?** The recommendation is closed, with the page's policy and the
  sender's name taken from the signed-in user. The page already says "Developer chat demo." If the hub stays open, state
  `AllowAnonymous` and the reason in its Design region.
- If closed, `chat-hub-connection.cs:40-43` must also forward the session when the page runs on the server. Without that, the hub
  refuses the page's own connection.
- This stays one finding with one task. The decision selects the fix; it does not change whether the finding is true.

### RR-hosts-06

**Verdict: Accept.** Challenge: `challenge/drift-1/RR-hosts-06.md` (Uphold, grok-4.7).

- Accepted text: `boundaries/hosts/opus-a1453e42-8fec-4720-bd56-54dc6312e396.md#RR-hosts-06`, now at `program.cs:300-308`.
- Rationale: a search of `source/` finds no `UseExceptionHandler`, `AddProblemDetails`, `IExceptionHandler`, or
  `UseStatusCodePages`. `RoleResolutionFailureMiddleware` handles one exception type.
- Correction to the challenge: it says api-server returns the same empty 500 in Development. It does not.
  `WebApplication.CreateBuilder` adds the developer exception page by itself in Development, and api-server uses that builder
  (`source/container-apps/api/projects/api-server/program.cs:54`). The finding stays limited to other environments.
- Added to the fix: call `UseExceptionHandler()` in `CommonServerModule` only outside Development. On api-server it would
  otherwise run inside the automatic page and replace the detailed errors.
- Limit noted by the challenger: a request that accepts only `text/html` still gets an empty 500. The app's own API client is not
  affected.

### RR-slices-11

**Verdict: Escalate, reason `contested-choice`.** Challenge: `challenge/drift-1/RR-slices-11.md` (Revise, grok-4.7).

The facts are not disputed. Whether to change the code is a choice, and both options are defensible.

Corrected claim: **Opportunity. The assistant and AI fields share the published `SiteSettings` row and its one version, so an
assistant save that overlaps a sign-in save returns 409.** No data is lost, because each setter changes only its own fields.

- Option A, split: keep the sign-in policy in `TimeWarp.Identity`, and move the assistant fields to their own row and version.
  Assistant changes would then stay out of the package, and the unrelated conflicts would stop. It breaks a published package and
  needs a migration for existing databases. `chat-target-resolver-application.cs` must still read the fields without a new
  reference to the settings slice.
- Option B, keep one row. `site-settings.cs:6-12` chooses "One row, one concurrency token" and expects the row to grow. That
  Design region is the only intent source found, and it supports this option. The cost is a rare 409 that a retry clears.
- Dropped from the finding, as the challenger advised:
  - Renaming `AuthenticationWiring`. Its Design gives a reason to keep the name.
  - Removing `EntraTenantAcceptanceInitialized`. Its Design keeps it to avoid a migration that rewrites stored rows. If option A
    is chosen, its migration could remove the column too.
- Suggested answer: option B until another assistant field or a second app gives a reason to split.
- Route: not set up yet. When `disposition.md` is written, count the escalated findings. One contested choice goes to `debate/`;
  several independent ones go to a single `rfc/rfc.md`. No task depends on this finding until then.

### RR-slices-13

**Verdict: Reject.** Challenge: `challenge/drift-1/RR-slices-13.md` (Refute, grok-4.7).

- Source evidence: `reverify/1-opus-f3a38ecd-c59d-467b-9c0b-8ce5719f2108.md#RR-slices-13`, confirmed here.
  - `.template.config/template.json:34` excludes the whole migrations folder from generated apps.
  - `tools/dev-cli/endpoints/db-init-command.cs:27-53` creates an app's first migration from its own model and keeps an existing
    history.
  - `tools/dev-cli/services/template-smoke/template-smoke-dev-cli.cs:76-79` fails when a generated app contains the template's
    migrations.
- The finding was true of the first snapshot. Task 668 fixed it before this drift pass.

## Recommendations step

Nothing to write in this pass. The reference asks for `recommendations-drift-1.md` and `proposed-architecture-drift-1.md` only when
`recommendations.md` is already checkpointed, and it does not exist yet. The `recommendations` phase takes these inputs:

- RR-authz-03 (`Revise`): use the corrected text above.
- RR-hosts-05 (`Accept`): name the open decision under Depends on.
- RR-hosts-06 (`Accept`): include the correction about Development.
- RR-slices-11 (`Escalate`): no task unless its route picks option A.
- RR-slices-13 (`Reject`): no task.

Status: complete
