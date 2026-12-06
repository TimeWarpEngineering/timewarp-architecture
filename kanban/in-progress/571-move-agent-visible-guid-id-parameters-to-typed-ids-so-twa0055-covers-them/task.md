# Move agent-visible Guid id parameters to typed ids so TWA0055 covers them

## Description

TWA0055 (task 567, PR #762) requires every typed-id parameter on an agent-visible catalog
action to have a `[ReferenceableResource]` list query with a matching `IdTypeName`. It does not
check `Guid`, and every agent-visible id today is a `Guid`, so the rule checks nothing:

- `Credentials.RenameCredential` / `RevokeCredential`: `credentialId`
- `Feedback.OpenFeedback`: `feedbackItemId`
- `Role.UpdateRole`: `command.RoleId`

Each already has a referenceable list (credential, feedback, role), so there is no gap today.
Moving these to typed ids (TypedId generator) makes TWA0055 enforce it for them and for every
future agent-visible id.

## Requirements

- The parameters above, and the contracts, handlers and list-query items they flow through, use
  typed ids (e.g. `CredentialId`, `FeedbackItemId`, `RoleId`) instead of `Guid`.
- Each `[ReferenceableResource]` list query's `IdTypeName` matches the new typed id, so the `@`
  reference flow (`page_context.references` idType → tool parameter) still lines up.
- No backward-compatibility constraint: this is a template and we own every caller. Choose the
  cleanest wire representation for typed ids and update every caller in the same change (SPA,
  server handlers, CLI, MCP/WebMCP tool schemas, tests). Do not keep Guid overloads, shims, or
  dual formats. Contract round-trip tests must pass with the chosen format.
- TWA0055 now reports on these actions and passes.

## Decision (Steven, 2026-12-06): shared ids project

One id type per concept, used everywhere: domain, contracts, handlers, SPA, route segments.
No mirror id in contracts and no `Guid` conversion at the edge. This is neither option A, B nor C
from `## Session`.

- Add one small project for the web typed ids that sits below both `web-domain` and
  `web-contracts`. Both reference it; the SPA gets it through `web-contracts`. It references only
  what `[TypedId]` needs (the attributes and the generators). Nothing else.
- `web-domain` still does not reference `web-contracts` or `timewarp-identity`, and
  `web-contracts` still does not reference `web-domain`.
- `RoleId` and `FeedbackItemId` move into that project. Each stays one file in its slice folder
  under a new filename suffix in `feature-filename-grammar.json` (for example `-ids.cs`); run
  `dev regenerate-generated` and commit what it writes. Pick the project name, suffix and
  namespace by `tw-csharp` and `tw-feature-placement`; a namespace says what the type is, not
  which folder or project holds it.
- `web-infrastructure` must still get the EF value converters for the moved ids (they are found
  through the assembly marker on referenced assemblies). Prove it with the existing role and
  feedback persistence tests.
- `UpdateRole`, the role queries, the feedback contracts and list items, and the SPA
  `OpenFeedback` / `UpdateRole` actions take the typed ids. Role and feedback routes use the
  typed-id segment added in commit ac8f45083.
- Comments and skill text that say a contract carries a raw `Guid` for these ids are corrected
  (`role-id-domain.cs` Design region, `tw-feature-placement`, `tw-web-api-contracts`,
  `tw-aggregate-pattern` where they describe id placement).
- `CredentialId` and `PrincipalId` stay in TimeWarp.Identity. Moving them is not this task.
- Gates add `dev template-smoke --matrix` (a new project in every variant), `dev lint-skills`,
  and `dev check-version` with the version and pins.

why: Steven 2026-12-06 "shared ids project seems to me to be the best design", after the
dependency-flow check and Andrew Lock's strongly-typed id series ("use the strongly-typed IDs
everywhere").

## Goal (implementer restatement)

TWA0055 only checks typed-id parameters on agent-visible catalog actions, and every such id is a
raw `Guid` today, so the rule checks nothing. Move the agent-visible ids (credential rename and
revoke, open feedback, update role) and the contracts, handlers and list items they flow through
onto their typed ids, so TWA0055 checks them and every later agent-visible id.

Acceptance:

- `RenameCredential` / `RevokeCredential` actions and commands take `CredentialId`;
  `OpenFeedback` and `GetFeedback` take `FeedbackItemId`; `UpdateRole` carries `RoleId`. No Guid
  overloads or dual formats remain on those paths; every caller (SPA pages, server handlers,
  WebMCP tool schemas, tests) uses the typed id.
- The wire form is the typed id's Guid string, in routes and JSON alike; the agent tool schema
  advertises a string (uuid), not an object.
- Each `[ReferenceableResource]` list item's `IdProperty` is the same typed id, so the `@`
  `idType` matches the tool parameter type.
- A TWA0055 test shows a typed id from a referenced assembly (as `CredentialId` is) is checked.
- Per the 2026-12-06 decision: a new `web-ids` project (layer suffix `-ids`, registered in
  `feature-filename-grammar.json`, outputs regenerated) holds `RoleId` and `FeedbackItemId`, one
  file each in their slice folder, in the slice namespace (`Features.Admin.Roles`,
  `Features.Feedback`). `web-domain` and `web-contracts` both reference it and nothing else
  changes in the layering. Role and feedback routes use `{RoleId:RoleId}` /
  `{FeedbackItemId:FeedbackItemId}`; role and feedback contracts, list items, handlers and SPA
  actions carry the typed ids. EF converters still reach the moved ids (role and feedback
  persistence tests pass). Design-region and skill text that says contracts carry a raw `Guid`
  for these ids is corrected.
- Build is clean (TWA0055 reports nothing because each id has its list), and the touched
  contract, agent and analyzer tests pass.

## Checklist

- [x] Confirm which typed ids already exist for these entities
- [x] Convert parameters, contracts, handlers, list-query items
- [x] Update `[ReferenceableResource]` `IdTypeName` where needed
- [x] Add a TWA0055 test case proving a Guid→typed-id action is now checked
- [x] All callers updated (SPA, handlers, CLI, MCP/WebMCP schemas); no Guid shims left
- [x] Shared ids project added; `RoleId` and `FeedbackItemId` moved; grammar regenerated
- [x] Role and feedback contracts, handlers, list items and SPA actions on typed ids
- [x] Contract serialization round-trip tests and agent tool tests pass
- [x] `dev build`, `dev template-smoke --matrix`, `dev lint-skills`, `dev check-version`

## Review

- Round 1: Done
- Round 2: Done
## Notes

Follow-up suggested in PR #762 (task 567).

Typed ids already exist: `CredentialId` (source/libraries/timewarp-identity/credentials/credential-id.cs), `RoleId` (source/container-apps/web/features/admin/roles/role-id-domain.cs) and `FeedbackItemId` (source/container-apps/web/features/feedback/feedback-item-id-domain.cs). The work is moving the agent-visible contracts, handlers, list-query items and SPA state actions (which still take `Guid`) onto them, not creating the types.
- Spec corrected 2026-12-06: removed the "wire format unchanged" requirement; no backward compat in the template (Steve 2026-12-06).

## Learnings

The `## Goal (implementer restatement)` matches the original requirements and the 2026-12-06 shared-ids decision. Round 2 rechecked that after the CI fix. No misread.

## Session

2026-12-06 implement pass (commit ac8f45083):

- Done, credentials: `[ApiRoute]` takes a typed-id segment (`{CredentialId:CredentialId}`).
  The contracts generator types the member with the id; the contract `RouteTemplate` and the
  FastEndpoints route both carry `{CredentialId:guid}` (shared `ApiRouteTemplate`, linked into
  the contracts generator and both analyzer packages). `CatalogAgentSchema` gives a typed id a
  `{"type":"string","format":"uuid"}` schema (it was an object with a `value` member, which
  cannot bind). RenameCredential / RevokeCredential commands, SPA actions, state, pages and tests
  use `CredentialId`; `GetCredentials.CredentialSummary.CredentialId` was already typed.
- Gates so far: `./bin/dev build` PASS (0 warnings). `./bin/dev test` on the touched files:
  analyzer TWA0055 tests, contracts-generator route tests, FastEndpoint generator tests,
  credential contract tests, both co-located credential runfiles, and the six web-server
  credential integration classes pass. `catalog-agent-tests.cs` could not run here: the shared
  AppHost user secrets still set `Authentication:Entra:AllowBootstrap` (removed by task 555), so
  web-server stops at startup. CI runs that suite.
- Blocked, roles and feedback: `RoleId` (`features/admin/roles/role-id-domain.cs`) and
  `FeedbackItemId` (`features/feedback/feedback-item-id-domain.cs`) compile into `web-domain`.
  `web-contracts` and the SPA cannot reference domain, and domain cannot reference contracts
  (profile-domain.cs, feedback-*-contracts.cs Design regions), so `UpdateRole.Command.RoleId`,
  `GetRoles.RoleDto.RoleId`, `GetFeedback.Query.FeedbackItemId`, the feedback list items and
  the SPA actions cannot name those types. The Notes line "not creating the types" assumed they
  could. Options:
  - A (recommended): a wire typed id in each slice's contracts, mirroring the domain id the way
    the wire enums mirror domain enums (`FeedbackStatus` in `Features.Feedback` and
    `Features.Feedback.Domain`). The contract-agreement analyzer gains "two Guid wrappers agree",
    so the pair is build-checked; application code aliases the domain id where both are in scope.
  - B: move the ids to an assembly both layers reference (RoleId next to PrincipalId in
    TimeWarp.Identity; FeedbackItemId has no such home today).
  - C: let web-domain reference web-contracts, reversing the stated layering rule.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e3c5ebf5-ac72-4885-82c8-79d36fc13dd3, max-turns 500, Blocked — 2026-12-06T10:59:43Z

2026-12-06 implement pass after the decision (shared ids project):

- `web-ids` project added (layer `ids`, suffix `-ids.cs`, registered in
  `feature-filename-grammar.json`; `dev regenerate-generated` outputs committed). It references
  only the `[TypedId]` generator. `web-domain` and `web-contracts` both reference it; neither
  references the other. `RoleId` (`admin/roles/role-id-ids.cs`) and `FeedbackItemId`
  (`feedback/feedback-item-id-ids.cs`) moved there, in the slice namespaces
  `Features.Admin.Roles` and `Features.Feedback`, so domain code still resolves them without a
  using.
- Role and feedback `[ApiRoute]`s use `{RoleId:RoleId}` / `{FeedbackItemId:FeedbackItemId}`.
  Role responses, `GetRoles.RoleDto`, feedback responses, `FeedbackAdminView`,
  `ListFeedback.Item`, `ListMyFeedback.Item`, the handlers, the SPA actions (`OpenFeedback`,
  `OpenFeedbackForAdmin`, reply/note/status/severity) and `RoleState.LastCreatedRoleId` carry the
  typed ids.
- Edges that still take a Guid, on purpose: Blazor page route tokens (the router binds only
  built-in types; the pages convert once, recorded in each page's Design region) and the
  platform authorization read ports (`RoleIds`, `IRolePermissionStore`, `AdminLockoutGuards`),
  which must not reference the Roles slice (TWA0009).
- Not done: the per-page screenshots. The AppHost was not started from this headless worker:
  task worktrees share the master AppHost user secrets, and a worker `dev run` rewrote the shared
  postgres password once before (2026-09-23).
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6e2de830-c7bd-4600-a93b-93ed66430fad, max-turns 500, Done — 2026-12-06T15:31:21Z

2026-12-06 evidence pass (evidence gate sent the walk back once):

- Screenshots captured without an AppHost: a temporary Playwright file in
  `tests/container-apps/web/web-spa-playwright-tests/` (not committed) booted the in-process
  Web.Server over its own Postgres test database (`PostgresWebHost`), signed in with a virtual
  passkey, filed one feedback item, and visited each touched page. For the passkey prompt it
  seeded an Entra credential and revoked the passkey in the store, then ran the prompt's
  add-passkey ceremony to reach the nickname form. Run with `./bin/dev test <file>`: PASS.
  13 shots copied into `evidence/`, one `evidence/readme.md` line each.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 37ec093b-f727-497b-918f-77021ae99544, max-turns 500, Done — 2026-12-06T15:40:54Z

- Review oracle: grok, 2026-12-06, round 1, effort 3, roster general. Disposition clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 0e5da4f6-2623-4736-8507-750098b0a5a9, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-06T15:51:31Z
- Review oracle: grok-4.7, 2026-12-06, round 2, effort 3, roster general, max-turns 200. Re-checked the CI palette-opt-out fix and the evidence pages. Disposition clean. Artifacts `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

2026-12-06 CI fix pass (PR #769 `ci (integration)` red, 10 web-spa-integration failures):

- Root cause for 8: `web-ids` runs the architecture generators under RootNamespace
  `TimeWarp.Architecture`, so it ships an internal `TimeWarp.Architecture.CommandPaletteOptOutAttribute`.
  In web-spa's generator pass `[CommandPaletteOptOut]` bound to that inaccessible type, and
  `ActionRosterSourceGenerator` treated any bound type as "someone else's attribute", so every
  opt-out reason was dropped and opted-out actions showed in Ctrl-K. The generator now ignores a
  binding only when the bound type is accessible from the compiling assembly; a regression test
  compiles a referenced assembly with the internal attribute.
- The other 2 were test data still on Guid: `ask-reference-tests.cs` expected `IdTypeName` "Guid"
  (now `FeedbackItemId`), and `credential-list-render-tests.cs` passed a Guid for the
  `CredentialId?` parameter.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f2da478b-6740-4b33-af8b-38305eb5b9ad, max-turns 500, Done — 2026-12-06T16:14:18Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session dd0e3b3c-d552-4192-ad93-5e78af59b78f, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-06T16:20:24Z

## Results

Role and feedback ids now travel as their typed ids end to end. A new `web-ids` project
(feature-filename layer `ids`, files `<name>-id-ids.cs`) holds `RoleId` and `FeedbackItemId`;
`web-domain` and `web-contracts` both reference it, so the Role and FeedbackItem roots, the role
and feedback contracts and list items, the handlers, the routes (`{RoleId:RoleId}`,
`{FeedbackItemId:FeedbackItemId}`) and the SPA actions use one id type per concept, with no mirror
type and no conversion between contract and domain. With the credential change from the first
pass (`RenameCredential` / `RevokeCredential` on `CredentialId`), every agent-visible id is a
typed id, so TWA0055 now checks `OpenFeedback`, `UpdateRole` and the credential actions; removing
the feedback `[ReferenceableResource]` lists makes the build fail with TWA0055 on
`OpenFeedbackActionSet.Action`. The wire text is unchanged (Guid "D" string; the agent tool
schema advertises a uuid string), and an empty id fails closed on read. EF value converters still
reach the moved ids through the generator's referenced-assembly marker. Skills
(`tw-feature-placement`, `tw-aggregate-pattern`, `tw-web-api-contracts`) and the `role-id`
Design region describe the `ids` layer. Blazor page route tokens stay `Guid` (the router binds
only built-in types); the three detail pages convert once when they send the action.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test tests/container-apps/web/web-contracts-tests/features/feedback/feedback-contracts-serialization-tests.cs tests/container-apps/web/web-contracts-tests/features/admin/roles/role-contracts-serialization-tests.cs`.
Expect: 0 warnings, 0 errors; `GetFeedback.Query` and `UpdateRole.Command` write the id as a Guid
string, round-trip it, and keep the `guid` route constraint. To see TWA0055 check a moved id,
delete both `[ReferenceableResource(` lines in `list-feedback-contracts.cs` and
`list-my-feedback-contracts.cs` and build: expect TWA0055 on `OpenFeedbackActionSet.Action`.

Gates (this pass):

- `./bin/dev build`: PASS, 0 warnings, 0 errors (includes `check-client-names`).
- `./bin/dev test` runfiles: `get-principal-tests.cs`, `list-principals-tests.cs`,
  `create-role-tests.cs`, `delete-role-validator-tests.cs`, `set-role-agent-scopes-tests.cs`,
  `set-role-permissions-tests.cs`, `update-role-validator-tests.cs`, `in-memory-role-store-tests.cs`,
  `agent-scope-approval-tests.cs`, `feedback-admin-tests.cs`, `feedback-filing-tests.cs`,
  `feedback-owner-name-tests.cs`, `feedback-attachment-submit-tests.cs`: all PASS
  (`set-role-permissions-tests.cs` first failed: its JSON round-trip built a command with no
  RoleId, which the typed id now refuses on read; the test now sets the id and asserts it).
- `./bin/dev test` web-contracts-tests: `role-contracts-serialization-tests.cs`,
  `feedback-contracts-serialization-tests.cs` (new): 10 classes PASS.
- `./bin/dev test` web-domain-tests `role-tests.cs`: PASS.
- `./bin/dev test` web-spa-integration-tests: `feedback-admin-state-tests.cs`,
  `role-detail-dirty-tests.cs`, `role-form-save-navigation-tests.cs`,
  `role-state-contract-actions-tests.cs`, `catalog-agent-feedback-page-context-tests.cs`,
  `catalog-agent-relay-tests.cs`, `feedback-list-dirty-tests.cs`: PASS (includes
  `CatalogAgent_Should`).
- `./bin/dev test` web-infrastructure-tests (EF converters for the moved ids):
  `role-model-mapping-tests.cs`, `ef-role-store-tests.cs`, `feedback-model-mapping-tests.cs`,
  `feedback-postgres-persistence-tests.cs`, `feedback-last-activity-migration-tests.cs`: 7 classes PASS.
- `./bin/dev test` web-server-integration-tests: `create-role-endpoint-tests.cs`,
  `create-role-handler-tests.cs`, `roles-endpoint-tests.cs` (UpdateThenDelete round trip over
  HTTP), `admin-feedback-authorization-agent-tests.cs`, `admin-feedback-authorization-human-tests.cs`: PASS.
- Not standalone runfiles (no `#if !JARIBU_MULTI` guard; CI runs them): `feedback-triage-world-tests.cs`,
  `feedback-attachment-world-tests.cs`, `permission-evaluator-fakes-tests.cs`, `catalog-agent-test-doubles.cs`.
- `./bin/dev template-smoke --variant` for each matrix variant: SmokeDefault, SmokeNoPostgres,
  SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeWebOnly: all SUCCEEDED (SmokeDefault ran
  the generated app's 520 co-located Jaribu tests). SmokeNoPostgres first failed on the new
  feedback contract test; feedback is excluded without postgres, so the global using is
  `#if(postgres)` and `template.json` excludes `web-contracts-tests/features/feedback/**`.
- `./bin/dev lint-skills`: PASS (17 skills).
- `./bin/dev check-version`: PASS. Source is `2.0.0-beta.36`, not yet on NuGet (latest
  beta.34), and the platform pins already read beta.36, so no further bump.
- CI fix pass: `./bin/dev build` PASS (0 warnings, 0 errors). `./bin/dev test`
  `action-roster-source-generator-tests.cs` (new referenced-internal-attribute case),
  `command-palette-tests.cs`, `ask-reference-tests.cs`, `credential-list-render-tests.cs`: all PASS
  (the three web-spa files were the 10 CI failures).
- Page screenshots: captured with Playwright against the in-process Web.Server and a Postgres
  test database (no AppHost; see `## Session`). Index: [evidence/readme.md](evidence/readme.md).
  - [evidence/settings-page.png](evidence/settings-page.png) (`SettingsPage.razor`)
  - [evidence/credential-list.png](evidence/credential-list.png) (`CredentialList.razor`)
  - [evidence/add-passkey-prompt.png](evidence/add-passkey-prompt.png) and
    [evidence/add-passkey-prompt-nickname.png](evidence/add-passkey-prompt-nickname.png) (`AddPasskeyPrompt.razor`)
  - [evidence/passkeys-page.png](evidence/passkeys-page.png) (`PasskeysPage.razor`)
  - [evidence/feedback-list-page.png](evidence/feedback-list-page.png) (`FeedbackListPage.razor`)
  - [evidence/feedback-item-page.png](evidence/feedback-item-page.png) (`FeedbackItemPage.razor`)
  - [evidence/feedback-admin-list-page.png](evidence/feedback-admin-list-page.png) (`FeedbackAdminListPage.razor`)
  - [evidence/feedback-admin-item-page.png](evidence/feedback-admin-item-page.png) (`FeedbackAdminItemPage.razor`)
  - [evidence/roles-list-page.png](evidence/roles-list-page.png) (`RolesListPage.razor`)
  - [evidence/role-form.png](evidence/role-form.png) (`RoleForm.razor`)
  - [evidence/role-detail-page.png](evidence/role-detail-page.png) (`RoleDetailPage.razor`)
  - [evidence/role-edit-form.png](evidence/role-edit-form.png) (`RoleEditForm.razor`)

### Review

Rounds 1 and 2, reviewer roster general, effort 3. Final counts (round 2): bug 0, suggestion 0, nit 0, open 0, fixed 0, wontfix 0. Disposition: clean. No wontfix and no escalation. Round 2 re-checked the CI fix (palette opt-out reasons kept when a referenced assembly ships the inaccessible attribute; SPA tests updated to `FeedbackItemId` and `CredentialId`) against the recorded build and those test results, and judged the evidence pages. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Parked

2026-12-06 at merge: PR #769 CI is red; refusing merge. check 'ci (integration)' (run 47669759719) concluded failure.

No failing command output.
