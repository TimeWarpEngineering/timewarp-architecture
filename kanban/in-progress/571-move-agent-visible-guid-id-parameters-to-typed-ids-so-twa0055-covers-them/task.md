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
- [ ] Convert parameters, contracts, handlers, list-query items
- [ ] Update `[ReferenceableResource]` `IdTypeName` where needed
- [x] Add a TWA0055 test case proving a Guid→typed-id action is now checked
- [ ] All callers updated (SPA, handlers, CLI, MCP/WebMCP schemas); no Guid shims left
- [ ] Shared ids project added; `RoleId` and `FeedbackItemId` moved; grammar regenerated
- [ ] Role and feedback contracts, handlers, list items and SPA actions on typed ids
- [ ] Contract serialization round-trip tests and agent tool tests pass
- [ ] `dev build`, `dev template-smoke --matrix`, `dev lint-skills`, `dev check-version`

## Notes

Follow-up suggested in PR #762 (task 567).

Typed ids already exist: `CredentialId` (source/libraries/timewarp-identity/credentials/credential-id.cs), `RoleId` (source/container-apps/web/features/admin/roles/role-id-domain.cs) and `FeedbackItemId` (source/container-apps/web/features/feedback/feedback-item-id-domain.cs). The work is moving the agent-visible contracts, handlers, list-query items and SPA state actions (which still take `Guid`) onto them, not creating the types.
- Spec corrected 2026-12-06: removed the "wire format unchanged" requirement; no backward compat in the template (Steve 2026-12-06).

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

## Results

## Parked

2026-12-06 at implement: Steve decides where the contract-visible RoleId and FeedbackItemId live: (A, recommended) contract-side ids that mirror the domain ids, checked by the contract-agreement analyzer; (B) a library both contracts and domain reference; or (C) let the domain project reference contracts. Today both ids are in web-domain, which contracts and the SPA cannot reference. The credential part is done and pushed; options are in the task file under ## Session.

No failing command output.
