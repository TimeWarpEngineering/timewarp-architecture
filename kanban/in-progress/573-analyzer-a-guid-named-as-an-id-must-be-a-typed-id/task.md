# Analyzer: a Guid named as an id must be a typed id

## Description

Nothing in the build requires an id to be a typed id. The three typed-id rules all start from
an id that is already typed:

- TWE006: a `[TypedId]` type must be a `readonly partial record struct`.
- TWA0055: a typed id on an agent-visible action needs a referenceable list query. It skips `Guid`.
- TWA0033: a referenceable resource needs an item id, and accepts a typed id or a `Guid`.

So "use a typed id" is remembered, not checked. A text search on master on 2026-12-06 (before
task 571 merged) found `Guid` members and parameters named `…Id` in 114 files under `source/`.
Some have a typed id that is not used: `OwnerPrincipalId`, `HumanPrincipalId`,
`AgentPrincipalId`, `SetByPrincipalId` and `AuthorPrincipalId` are `Guid` although `PrincipalId`
exists. Others have no typed id yet: `LinkId`, `AttachmentId`, `TodoListId`, `TodoItemId`,
`UserId`.

This task adds the rule and brings the code under it.

## Requirements

### The rule

- A new diagnostic in the convention analyzers, with the next free TWA id from the header of
  `source/analyzers/timewarp-architecture-convention-analyzers/AnalyzerReleases.Unshipped.md`.
- It reports a property, field, parameter or record parameter whose type is `Guid` or `Guid?`
  and whose name is `Id` or ends in `Id`. It also reports a collection of `Guid` whose name ends
  in `Ids`.
- The message names the member and says to use a `[TypedId]` type, or to mark the member as an
  external id with a reason.
- Generated code is exempt.

### External ids

- Some Guids are not ids of ours: the Entra tenant (`TenantId`, `HomeTenantId`), a request
  correlation id, a tool call id. Each such member carries one attribute that takes a reason, in
  the way `[HandlerStamped(reason)]` does for TWA0055. An empty reason is reported.
- There is no name list and no `.editorconfig` exclusion. The opt-out is on the member, with
  its reason beside it.
- Pick the attribute name by what it says about the member.

### Bringing the code under it

- Warnings are errors, so the rule lands with every hit fixed in the same change.
- A member whose typed id exists moves to it (`PrincipalId` for the `…PrincipalId` members).
- A concept with no typed id gets one, placed by the rule task 571 set: an id that contracts
  and domain both name lives in the shared ids project.
- No `Guid` overload, shim or second format is kept. We own every caller: SPA, handlers, CLI,
  MCP and WebMCP schemas, tests.
- The wire form stays the Guid string the generator's JSON converter writes. Contract
  round-trip tests pass.
- TWA0033 stops accepting a `Guid` item id once no referenceable resource has one.

### Reference

- `tw-csharp` or `tw-web-api-contracts` (whichever owns ids today) states the rule in one place
  and names the diagnostic.
- The analyzer file has Purpose and Design regions.

## Checklist

- [x] List every hit and sort it: typed id exists, typed id to add, external id. Put the list
      in `## Notes` before converting
- [x] Analyzer, its tests, and the `AnalyzerReleases.Unshipped.md` row
- [x] External-id attribute and its reason check
- [x] Missing typed ids added in the shared ids project
- [x] Every hit converted or marked external; no `Guid` shims
- [x] TWA0033 tightened
- [x] Skill text
- [x] `dev build`, `dev template-smoke --matrix`, `dev lint-skills`, `dev check-version`
      (version and pins), `ganda repo audit` (audit: the host audit step runs it)


## Results

TWA0056 is a new convention analyzer: a `Guid` or `Guid?` field, property, parameter or record
parameter named `Id` / `…Id`, a `Guid` collection named `…Ids`, a `.razor` `@code` member of that
shape, and an `[ApiRoute]` segment `{…Id:guid}` must be a `[TypedId]` type or carry
`[ExternalId(reason)]` (new attribute; a blank reason is reported). Every hit is converted in this
change: principal ids are `PrincipalId`, role ids and the `RoleIds` constants are `RoleId`, link
and attachment ids moved to web-ids and are used everywhere, `TodoItemId`, `TodoListId`,
`WebMcpCallId` and `AgentConversationId` are new, the Entra tenant and object ids and the
analytics correlation token are `[ExternalId]`, and the unused `ICurrentUserService` is removed.
The filer feedback item page now uses the item title as its heading and labels the receipt id, kind,
status and permalink.
Typed-id route segments replace `{…Id:guid}`. TWA0033 now requires a typed item id. The JSON
values stay Guid strings and the EF model is unchanged (no migration). Member names follow
TWA0023, so `LinkId` and `AttachmentId` are now `AgentHumanLinkId` and `FeedbackAttachmentId` on
the wire. `[TypedId]` now keeps the declared accessibility. The rule is written up in
`tw-web-api-contracts` (`references/typed-ids.md`).

### How to validate

Smoke: in a clone of the branch run `./bin/dev build`, then add `public System.Guid OrderId { get; set; }`
to any class under `source/container-apps/web/features/` and build again; remove it after.
Expect: the first build passes with 0 warnings; the second fails with TWA0056 naming `OrderId`.
Marking it `[ExternalId("…")]` makes it pass, and `[ExternalId(" ")]` fails again.

Smoke: `./bin/dev test --project timewarp-architecture-analyzers-tests --filter-class Should_Require_Typed_Ids`.
Expect: pass (member kinds, collections, Razor `@code`, route segments, exemptions).

Smoke: open `/Admin/Roles/{id}`, `/Admin/Principals/{id}`, `/Admin/Feedback/{id}`, `/Feedback/{id}`
and `/AgentLinks` in the running app.
Expect: each loads its record as before ([evidence](evidence/readme.md)).

### Gates

- `./bin/dev build` (solution plus timewarp-testing-tests, api-jaribu-tests, web-jaribu-tests): PASS 0 errors, 0 warnings (last run after the final commit's changes, 110.5 s)
- `./bin/dev template-smoke --matrix`: SUCCEEDED (SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoGrpc, SmokeNoYarp, SmokeWebOnly). Two earlier runs failed: literal `TimeWarp.Architecture.Attributes` usings (sourceName rewrite), then the SPA `[TypedId]` namespace in package mode and `RoleId` without postgres; both fixed
- `./bin/dev lint-skills`: passed (after moving the rule to `references/typed-ids.md`; SKILL.md had gone over 500 lines)
- `./bin/dev check-version`: passed (source 2.0.0-beta.36 is unreleased; pins already 2.0.0-beta.36, no bump)
- `dotnet tool run dotnet-ef migrations has-pending-model-changes` (web-infrastructure, PostgresDbContext): no changes
- `./bin/dev deps check`: not run (no package reference changed)
- `ganda repo audit`: left to the host audit step

### Test files

- source/container-apps/web/features/admin/principals/effective-roles-resolver-tests.cs: passed
- source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs: passed
- source/container-apps/web/features/admin/principals/list-principals/list-principals-tests.cs: passed
- source/container-apps/web/features/admin/principals/set-principal-agent-scopes/set-principal-agent-scopes-tests.cs: passed
- source/container-apps/web/features/admin/principals/set-principal-roles/set-principal-roles-tests.cs: failed once (round-trip command had an empty route PrincipalId; the typed JSON converter rejects empty), fixed in the test, rerun passed
- source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs: passed
- source/container-apps/web/features/admin/roles/delete-role/delete-role-validator-tests.cs: passed
- source/container-apps/web/features/admin/roles/in-memory-role-store-tests.cs: passed
- source/container-apps/web/features/admin/roles/set-role-agent-scopes/set-role-agent-scopes-tests.cs: passed
- source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-tests.cs: passed
- source/container-apps/web/features/admin/roles/update-role/update-role-validator-tests.cs: passed
- source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-tests.cs: passed
- source/container-apps/web/features/agent-chat/site-xai-api-key-tests.cs: passed
- source/container-apps/web/features/agent-chat/user-xai-api-key-tests.cs: passed
- source/container-apps/web/features/agent-chat/xai-api-key-status-tests.cs: passed
- source/container-apps/web/features/agent-links/agent-human-link-tests.cs: passed
- source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-tests.cs: passed
- source/container-apps/web/features/authorization/permission-ids-tests.cs: passed
- source/container-apps/web/features/feedback/feedback-admin-tests.cs: passed
- source/container-apps/web/features/feedback/feedback-attachment-submit-tests.cs: passed
- source/container-apps/web/features/feedback/feedback-attachment-tests.cs: passed
- source/container-apps/web/features/feedback/feedback-filing-tests.cs: passed
- source/container-apps/web/features/feedback/feedback-owner-name-tests.cs: passed
- source/container-apps/web/features/feedback/feedback-triage-tests.cs: passed
- source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs: passed; rerun standalone after the #:property attributes-namespace change: passed
- source/container-apps/web/features/profile/get-profile/get-profile-tests.cs: passed
- source/container-apps/web/features/profile/update-profile/update-profile-tests.cs: passed
- source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs: passed; rerun standalone after the #:property attributes-namespace change: passed
- source/container-apps/web/features/settings/resolve-entra-tenant/resolve-entra-tenant-tests.cs: passed; rerun standalone after the #:property attributes-namespace change: passed
- source/container-apps/web/platform/authorization/agent-scope-approval-tests.cs: passed
- source/container-apps/web/platform/authorization/permission-evaluator-agent-tests.cs: passed
- source/container-apps/web/platform/authorization/permission-evaluator-tests.cs: passed
- tests/analyzers/timewarp-architecture-analyzers-tests/guid-id-analyzer-tests.cs: passed
- tests/analyzers/timewarp-architecture-analyzers-tests/referenceable-resource-analyzer-tests.cs: passed
- tests/container-apps/web/web-contracts-tests/features/admin/roles/role-contracts-serialization-tests.cs: passed
- tests/container-apps/web/web-contracts-tests/features/identity/get-current-session-response-should.cs: passed
- tests/foundation/foundation-infrastructure-tests/aggregate-db-context-tests.cs: passed
- tests/libraries/timewarp-identity-tests/entra-tenant-resolver-tests.cs: passed
- tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs: passed
- tests/container-apps/web/web-infrastructure-tests/ef-role-store-tests.cs: passed
- tests/container-apps/web/web-infrastructure-tests/feedback-last-activity-migration-tests.cs: passed
- tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs: passed
- tests/container-apps/web/web-infrastructure-tests/postgres-connection-recovery-tests.cs: passed
- tests/container-apps/web/web-infrastructure-tests/role-catalog-agreement-tests.cs: passed
- tests/container-apps/web/web-infrastructure-tests/role-migration-seed-tests.cs: passed
- tests/container-apps/web/web-infrastructure-tests/role-model-mapping-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-get-principal-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/admin/principals/role-resolution-failure-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/admin/roles/create-role/create-role-endpoint-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/admin/roles/roles-authorization-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/admin/roles/roles-endpoint-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/admin/roles/set-role-permissions-lockout-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-api-key-admin-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-chat-telemetry-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-chat-upstream-fake-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-chat-upstream-key-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-chat-upstream-policy-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-agent-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-human-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/agent-scope-approval-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-bootstrap-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-rejection-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-id-token-claims-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-issuer-validator-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-scheme-registration-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-bootstrap-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-last-used-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-link-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/passkey-audience-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-pages-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/profile/get-profile-session-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/settings/authentication-setup-checklist-endpoint-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-endpoint-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-seed-on-read-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/open-api-binary-content-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/open-api-delete-request-body-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/open-api-operation-security-tests.cs: passed
- tests/container-apps/web/web-server-integration-tests/open-api-operation-tags-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/components/page-breadcrumb-trail-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-tenant-lookup-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/admin/feedback-admin-state-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/admin/principal-state-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-detail-dirty-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-form-save-navigation-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/agent-links/agent-link-onboarding-prompt-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/application/agent-ask-readiness-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/application/ask-reference-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/application/ask-rejection-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/application/ask-settings-menu-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/application/ask-starter-prompts-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/feedback/safe-markdown-render-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/identity/credential-availability-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/identity/passkey-ceremony-failure-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-state-tests.cs: passed
- tests/container-apps/web/web-spa-integration-tests/features/profiles/sign-out-state-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/agent-links-onboarding-playwright-tests.cs: passed (rerun after adding the agent-links.png capture: passed)
- tests/container-apps/web/web-spa-playwright-tests/ask-panel-design-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/breadcrumb-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/clear-xai-api-key-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/design-system-catalog-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-admin-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/feedback-missing-file-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/page-context-redaction-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/role-pages-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/web-mcp-tool-hints-playwright-tests.cs: passed
- tests/foundation/foundation-domain-tests/entity-tests.cs: `./bin/dev test --project foundation-domain-tests` passed (the file's class names overlap, so dev test refuses the file alone)
- tests/container-apps/web/web-spa-integration-tests/features/profiles/sign-out-state-tests.cs: failed in the batch (reflection seed used List<Guid> for AuthorizationState.RolesList), fixed to List<RoleId>, rerun passed
- tests/analyzers/timewarp-architecture-analyzers-tests/guid-id-analyzer-tests.cs: passed again after the Razor `@code` change (`./bin/dev test --project timewarp-architecture-analyzers-tests --filter-class Should_Require_Typed_Ids`)

Not standalone (no `#if !JARIBU_MULTI` guard and no registered test class; covered by the runfiles
or classes that include them, and by CI): source/container-apps/web/features/agent-chat/user-xai-api-key-harness-tests.cs,
source/container-apps/web/features/feedback/feedback-attachment-world-tests.cs,
source/container-apps/web/features/feedback/feedback-postgres-stores-tests.cs,
source/container-apps/web/features/feedback/feedback-triage-world-tests.cs,
source/container-apps/web/platform/authorization/permission-evaluator-fakes-tests.cs, the test fixtures and
global-usings files under tests/ that this change edited, tests/foundation/*/test-*-ids.cs.

### Evidence

Screenshots from the Playwright suites (in-process Web.Server, no AppHost), listed in
[evidence/readme.md](evidence/readme.md):
[principal-detail-page](evidence/principal-detail-page.png), [role-detail-page](evidence/role-detail-page.png),
[feedback-admin-item-page](evidence/feedback-admin-item-page.png), [feedback-owner-link](evidence/feedback-owner-link.png),
[feedback-item-page](evidence/feedback-item-page.png), [feedback-body](evidence/feedback-body.png),
[feedback-list-page](evidence/feedback-list-page.png), [authentication-page](evidence/authentication-page.png),
[agent-links-page](evidence/agent-links-page.png), [agent-ask](evidence/agent-ask.png),
[web-mcp-agent-surface](evidence/web-mcp-agent-surface.png). Each file is named for the touched component it shows.

### Review

Round 1 (general, effort 3) is in [review/round-1/merged.md](review/round-1/merged.md). Both suggestions are fixed in implement-fix-2:
M1, the `tw-web-api-contracts` attribute table, validation checklist and `route-grammar.md` examples no longer show an id-named `{…Id:guid}` segment;
M2, the filer permalink page `/Feedback/{FeedbackItemId}` uses the item title as its heading, labels Receipt, Kind, Status and Link, and the permalink text is "Permalink"
([feedback-item-page](evidence/feedback-item-page.png)).

Fix-pass gates:

- `./bin/dev build`: PASS 0 errors, 0 warnings (88.0 s)
- tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-playwright-tests.cs: passed (opens the item page by its permalink)
- tests/container-apps/web/web-spa-playwright-tests/feedback-missing-file-playwright-tests.cs: passed
- tests/container-apps/web/web-spa-playwright-tests/screenshot-playwright-tests.cs: passed
- `./bin/dev lint-skills`: passed (17 skills)

Round 2 (general, effort 1) re-checked that fix and the eleven evidence screenshots. M1 and M2 stay fixed. No new findings. Disposition is clean (0 open): [review/disposition.md](review/disposition.md), ledger [review/round-2/merged.md](review/round-2/merged.md), framework [review/review-framework.md](review/review-framework.md). Counts: suggestion 0 open / 2 fixed / 0 wontfix; bug 0; nit 0.

### CI fix pass (PR #770, run 47693522023)

`ci (fast)` failed in `timewarp-architecture-sourcegenerator-tests`:
`ResourceReferenceRegistryGenerator_Tests.Should_Emit_An_Entry_Per_Marked_Contract` still expected
the `gadget` entry with a `Guid` item id. TWA0033's shape now rejects a raw Guid, so the generator
skips it. The fixture now gives `ListGadgets` a `[TypedId]`-shaped `GadgetId` (the entry's id type
is `GadgetId`), and adds `ListSprockets` with a Guid item id, which
`Should_Skip_Bad_Shapes_And_Repeated_Prefixes` expects to be skipped.

- `./bin/dev build`: PASS 0 errors, 0 warnings (93.7 s)
- tests/analyzers/timewarp-architecture-sourcegenerator-tests/resource-reference-registry-generator-tests.cs: `./bin/dev test --project timewarp-architecture-sourcegenerator-tests` passed (not a standalone runfile; the whole project ran)

### CI fix pass 2 (PR #770, run 47695361583)

`ci (integration)` failed in `web-server-integration-tests`:
`RequestAgentHumanLink_Given_.HumanPrincipalId_Should_Be_A_Described_Uuid_With_An_Example` read
`format` from the `humanPrincipalId` property. That property is now a `PrincipalId`, so the
document writes it as a `$ref` to the `TimeWarpIdentityPrincipalId` component (type string, format
uuid) with the description and example beside the `$ref`. The document is right; the test now
follows the `$ref` for type and format and still checks the description and example on the property.

- `./bin/dev build`: PASS 0 errors, 0 warnings (83.6 s)
- tests/container-apps/web/web-server-integration-tests/open-api-request-agent-human-link-tests.cs: failed before the fix (KeyNotFoundException 'format', same as CI), passed after

### Review round 3

Round 3 (general, effort 3) re-checked the CI fixture in `e7ffa7d32` and the eleven evidence screenshots. M1 and M2 stay fixed. `ListGadgets` now emits id type `GadgetId`, and `ListSprockets` (a Guid item id) is expected to be skipped, which matches TWA0033 and is stated in the CI fix pass above. No new findings. Disposition stays clean (0 open): [review/disposition.md](review/disposition.md), ledger [review/round-3/merged.md](review/round-3/merged.md), framework [review/review-framework.md](review/review-framework.md). Counts: suggestion 0 open / 2 fixed / 0 wontfix; bug 0; nit 0.

### Review round 4

Round 4 (general, effort 3) re-checked the OpenAPI follow in `6b150e821` and the eleven evidence screenshots. M1 and M2 stay fixed. The agent-link test reads `type` string and `format` uuid from the `PrincipalId` component the property `$ref`s, and still checks the description and example on the property, which matches the CI fix pass 2 note above. No new findings. Disposition stays clean (0 open): [review/disposition.md](review/disposition.md), ledger [review/round-4/merged.md](review/round-4/merged.md), framework [review/review-framework.md](review/review-framework.md). Counts: suggestion 0 open / 2 fixed / 0 wontfix; bug 0; nit 0.

## Goal (implementer restatement)

Make "an id is a typed id" a build check instead of a habit, and bring all code under it.

- New convention diagnostic TWA0056 (next free id): a Guid or Guid? field, property, method or
  constructor parameter, or record positional parameter named `Id` / `…Id`, or a Guid collection
  named `…Ids`, is reported. Generated code is exempt. The message names the member and offers
  two fixes: a `[TypedId]` type, or `[ExternalId(reason)]`.
- `[ExternalId(reason)]` in the attributes package marks a Guid another system mints (Entra tenant
  and object ids, correlation tokens). A blank reason is reported. No name list and no
  `.editorconfig` switch.
- Every hit is converted in this change (warnings are errors): existing typed ids are used
  (`PrincipalId`, `RoleId`, `FeedbackItemId`, `FeedbackAttachmentId`, `AgentHumanLinkId`); ids
  that contracts and domain both name live in web-ids; missing ids are added. No Guid overloads
  or shims. The wire form stays the Guid string; contract round-trip tests stay green.
- TWA0033 stops accepting a Guid item id.
- One skill states the rule and names TWA0056; the analyzer has Purpose and Design regions.
- Done when `dev build` (solution plus the Jaribu aggregators outside it) is clean with the rule
  on, the analyzer tests and the touched test files pass, and the list below is converted.

## Depends on

- 571

## Session

- Created: ab81c5d3-52a2-4eb4-a562-0fb64ba2a280 (2026-12-06)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-sonnet-5-5), session 626d79e9-5010-412e-b52a-86108c130b4e, max-turns 500, Done — 2026-12-06T19:20:55Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ab992a94-afea-4cea-853d-60bd466001bd, max-turns 500, Done — 2026-12-06T19:21:39Z
- Review oracle: general (grok), session a5d939cb-2de9-4168-ade8-b7ba1ba53185, effort 3, round 1, 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session a5d939cb-2de9-4168-ade8-b7ba1ba53185, max-turns 200, artifacts general.md, merged.md — 2026-12-06T19:34:25Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 23cd768a-0204-4daa-8e90-92938719ecf0, max-turns 500, Done — 2026-12-06T19:41:18Z
- Review oracle: general (grok), session 923327a3-5dd5-42c5-9c0c-5c1a6d1fa261, effort 1, round 2, 2026-12-07
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 319c0409-d721-4d08-b515-0df2f0595bd1, max-turns 500, Done — 2026-12-06T19:58:27Z
- Review oracle: general (grok), session a4bf2004-2164-44e6-a6c0-a1754880c161, effort 3, round 3, 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session a4bf2004-2164-44e6-a6c0-a1754880c161, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-06T20:03:36Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ca7620f3-786a-48dd-8072-899b1727cbed, max-turns 500, Done — 2026-12-06T20:17:54Z
- Review oracle: general (grok), session b97b99cb-58a0-40b1-b1dc-89926f224534, effort 3, round 4, 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session b97b99cb-58a0-40b1-b1dc-89926f224534, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-06T20:23:52Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
- Round 3: Done
- Round 4: Done
## Notes

### Sorted TWA0056 hits (solution build, 2026-12-06)

From a build of the solution with the rule on. 265 declarations in 128 files.

#### Typed id exists (175)

- **AgentHumanLinkId (moves to web-ids)** (14): source/container-apps/web/features/agent-links/approve-agent-human-link/approve-agent-human-link-contracts.cs:28 `LinkId`, source/container-apps/web/features/agent-links/approve-agent-human-link/approve-agent-human-link-contracts.cs:32 `linkId`, source/container-apps/web/features/agent-links/deny-agent-human-link/deny-agent-human-link-contracts.cs:28 `LinkId`, source/container-apps/web/features/agent-links/deny-agent-human-link/deny-agent-human-link-contracts.cs:32 `linkId`, source/container-apps/web/features/agent-links/human-ux-contracts.cs:30 `Id`, source/container-apps/web/features/agent-links/human-ux-contracts.cs:38 `id`, source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-contracts.cs:32 `LinkId`, source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-contracts.cs:40 `linkId`, source/container-apps/web/features/agent-links/request-agent-human-link/request-agent-human-link-contracts.cs:46 `LinkId`, source/container-apps/web/features/agent-links/request-agent-human-link/request-agent-human-link-contracts.cs:50 `linkId`, source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.approve.cs:21 `LinkId`, source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.approve.cs:23 `linkId`, source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.deny.cs:20 `LinkId`, source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.deny.cs:22 `linkId`
- **FeedbackAttachmentId (moves to web-ids)** (16): source/container-apps/web/features/feedback/download-feedback-attachment/download-feedback-attachment-contracts.cs:25 `attachmentId`, source/container-apps/web/features/feedback/feedback-contract-map-application.cs:37 `AttachmentId`, source/container-apps/web/features/feedback/get-feedback/get-feedback-contracts.cs:109 `AttachmentId`, source/container-apps/web/features/feedback/get-feedback/get-feedback-contracts.cs:124 `attachmentId`, source/container-apps/web/features/feedback/remove-feedback-attachment/remove-feedback-attachment-contracts.cs:37 `AttachmentId`, source/container-apps/web/features/feedback/remove-feedback-attachment/remove-feedback-attachment-contracts.cs:39 `attachmentId`, source/container-apps/web/features/feedback/submit-feedback/submit-feedback-contracts.cs:115 `AttachmentIds`, source/container-apps/web/features/feedback/submit-feedback/submit-feedback-contracts.cs:124 `attachmentIds`, source/container-apps/web/features/feedback/submit-feedback/submit-feedback-contracts.cs:57 `AttachmentIds`, source/container-apps/web/features/feedback/upload-feedback-attachment/upload-feedback-attachment-contracts.cs:51 `AttachmentId`, source/container-apps/web/features/feedback/upload-feedback-attachment/upload-feedback-attachment-contracts.cs:62 `attachmentId`, source/container-apps/web/projects/web-spa/features/feedback/feedback-state.cs:38 `AttachmentId`, source/container-apps/web/projects/web-spa/features/feedback/feedback-state.remove-feedback-attachment.cs:27 `attachmentId`, source/container-apps/web/projects/web-spa/features/feedback/feedback-state.remove-feedback-attachment.cs:32 `AttachmentId`, tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-fixture.cs:84 `attachmentIds`, tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs:25 `AttachmentId`
- **FeedbackItemId** (8): source/container-apps/web/features/feedback/feedback-permalink-application.cs:14 `feedbackItemId`, source/container-apps/web/features/feedback/feedback-problems-application.cs:79 `unavailableIds`, tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-fixture.cs:119 `itemId`, tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-fixture.cs:127 `itemId`, tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-fixture.cs:47 `itemId`, tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-fixture.cs:50 `itemId`, tests/container-apps/web/web-spa-integration-tests/features/admin/feedback-admin-state-tests.cs:21 `ItemId`, tests/container-apps/web/web-spa-playwright-tests/feedback-missing-file-playwright-tests.cs:115 `itemId`
- **PrincipalId** (95): source/container-apps/web/features/agent-chat/clear-xai-api-key/clear-xai-api-key-contracts.cs:44 `setByPrincipalId`, source/container-apps/web/features/agent-chat/get-xai-api-key-status/get-xai-api-key-status-contracts.cs:43 `setByPrincipalId`, source/container-apps/web/features/agent-chat/set-xai-api-key/set-xai-api-key-contracts.cs:48 `setByPrincipalId`, source/container-apps/web/features/agent-chat/site-xai-api-key-application.cs:148 `setByPrincipalId`, source/container-apps/web/features/agent-chat/site-xai-api-key-application.cs:190 `setByPrincipalId`, source/container-apps/web/features/agent-chat/site-xai-api-key-application.cs:32 `setByPrincipalId`, source/container-apps/web/features/agent-chat/site-xai-api-key-application.cs:36 `setByPrincipalId`, source/container-apps/web/features/agent-chat/site-xai-api-key-application.cs:48 `SetByPrincipalId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:132 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:187 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:215 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:235 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:24 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:28 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:33 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:36 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:38 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-application.cs:83 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-names-contracts.cs:19 `userId`, source/container-apps/web/features/agent-chat/user-xai-api-key-names-contracts.cs:21 `userId`, source/container-apps/web/features/agent-chat/xai-api-key-status-contracts.cs:41 `SetByPrincipalId`, source/container-apps/web/features/agent-chat/xai-api-key-status-contracts.cs:57 `setByPrincipalId`, source/container-apps/web/features/agent-chat/xai-api-key-status-contracts.cs:85 `SetByPrincipalId`, source/container-apps/web/features/agent-links/agent-human-link-domain.cs:19 `agentPrincipalId`, source/container-apps/web/features/agent-links/agent-human-link-domain.cs:20 `humanPrincipalId`, source/container-apps/web/features/agent-links/agent-human-link-domain.cs:33 `AgentPrincipalId`, source/container-apps/web/features/agent-links/agent-human-link-domain.cs:34 `HumanPrincipalId`, source/container-apps/web/features/agent-links/agent-human-link-domain.cs:39 `agentPrincipalId`, source/container-apps/web/features/agent-links/agent-human-link-domain.cs:39 `humanPrincipalId`, source/container-apps/web/features/agent-links/human-ux-contracts.cs:34 `AgentPrincipalId`, source/container-apps/web/features/agent-links/human-ux-contracts.cs:36 `HumanPrincipalId`, source/container-apps/web/features/agent-links/human-ux-contracts.cs:38 `agentPrincipalId`, source/container-apps/web/features/agent-links/human-ux-contracts.cs:38 `humanPrincipalId`, source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-contracts.cs:34 `AgentPrincipalId`, source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-contracts.cs:36 `HumanPrincipalId`, source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-contracts.cs:40 `agentPrincipalId`, source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-contracts.cs:40 `humanPrincipalId`, source/container-apps/web/features/agent-links/request-agent-human-link/request-agent-human-link-contracts.cs:32 `HumanPrincipalId`, source/container-apps/web/features/feedback/feedback-activity-domain.cs:22 `authorPrincipalId`, source/container-apps/web/features/feedback/feedback-activity-domain.cs:43 `AuthorPrincipalId`, source/container-apps/web/features/feedback/feedback-activity-domain.cs:57 `authorPrincipalId`, source/container-apps/web/features/feedback/feedback-activity-domain.cs:74 `authorPrincipalId`, source/container-apps/web/features/feedback/feedback-activity-domain.cs:92 `authorPrincipalId`, source/container-apps/web/features/feedback/feedback-activity-entry-contracts.cs:28 `AuthorPrincipalId`, source/container-apps/web/features/feedback/feedback-activity-entry-contracts.cs:49 `authorPrincipalId`, source/container-apps/web/features/feedback/feedback-admin-view-contracts.cs:35 `OwnerPrincipalId`, source/container-apps/web/features/feedback/feedback-admin-view-contracts.cs:68 `ownerPrincipalId`, source/container-apps/web/features/feedback/feedback-attachment-domain.cs:39 `ownerPrincipalId`, source/container-apps/web/features/feedback/feedback-attachment-domain.cs:55 `OwnerPrincipalId`, source/container-apps/web/features/feedback/feedback-attachment-domain.cs:70 `ownerPrincipalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:152 `adminPrincipalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:178 `principalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:201 `adminPrincipalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:204 `filerPrincipalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:214 `adminPrincipalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:217 `authorPrincipalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:234 `principalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:55 `ownerPrincipalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:75 `OwnerPrincipalId`, source/container-apps/web/features/feedback/feedback-item-domain.cs:94 `ownerPrincipalId`, source/container-apps/web/features/feedback/feedback-owner-names-application.cs:47 `ownerPrincipalIds`, source/container-apps/web/features/feedback/feedback-owner-names-application.cs:62 `ownerPrincipalId`, source/container-apps/web/features/feedback/i-feedback-attachment-store-application.cs:34 `ownerPrincipalId`, source/container-apps/web/features/feedback/i-feedback-attachment-store-application.cs:39 `ownerPrincipalId`, source/container-apps/web/features/feedback/i-feedback-attachment-store-application.cs:46 `ownerPrincipalId`, source/container-apps/web/features/feedback/i-feedback-store-application.cs:25 `ownerPrincipalId`, source/container-apps/web/features/feedback/list-feedback/list-feedback-contracts.cs:142 `OwnerPrincipalId`, source/container-apps/web/features/feedback/list-feedback/list-feedback-contracts.cs:165 `ownerPrincipalId`, source/container-apps/web/features/feedback/submit-feedback/submit-feedback-handler-application.cs:180 `ownerId`, source/container-apps/web/features/feedback/submit-feedback/submit-feedback-handler-application.cs:228 `ownerId`, source/container-apps/web/features/feedback/unavailable-feedback-storage-application.cs:106 `ownerPrincipalId`, source/container-apps/web/features/feedback/unavailable-feedback-storage-application.cs:37 `ownerPrincipalId`, source/container-apps/web/features/feedback/unavailable-feedback-storage-application.cs:83 `ownerPrincipalId`, source/container-apps/web/features/feedback/unavailable-feedback-storage-application.cs:91 `ownerPrincipalId`, source/container-apps/web/features/identity/get-current-user/get-current-user-contracts.cs:26 `UserId`, source/container-apps/web/features/profile/get-profile/get-profile-handler-application.cs:97 `userId`, source/container-apps/web/features/profile/profile-directory-application.cs:23 `principalIds`, source/container-apps/web/features/profile/profile-email-lookup-application.cs:21 `principalId`, source/container-apps/web/platform/postgres/protected-secret-infrastructure.cs:34 `SetByPrincipalId`, source/container-apps/web/platform/postgres/protected-secret-infrastructure.cs:42 `setByPrincipalId`, source/container-apps/web/platform/postgres/protected-secret-infrastructure.cs:55 `setByPrincipalId`, source/container-apps/web/platform/profile/i-profile-directory-application.cs:22 `principalIds`, source/container-apps/web/platform/profile/i-profile-email-lookup-application.cs:15 `principalId`, source/container-apps/web/platform/profile/profile-directory-entry-application.cs:15 `PrincipalId`, source/container-apps/web/platform/protected-secrets/protected-secret-store-application.cs:24 `SetByPrincipalId`, source/container-apps/web/platform/protected-secrets/protected-secret-store-application.cs:55 `setByPrincipalId`, source/container-apps/web/platform/protected-secrets/unavailable-protected-secret-store-application.cs:29 `setByPrincipalId`, source/container-apps/web/projects/web-spa/features/admin/ai/xai-api-key-state/xai-api-key-state.cs:39 `SetByPrincipalId`, source/container-apps/web/projects/web-spa/features/admin/principals/principal-state/principal-state.open-principal.cs:25 `principalId`, source/container-apps/web/projects/web-spa/features/admin/principals/principal-state/principal-state.open-principal.cs:30 `PrincipalId`, source/container-apps/web/projects/web-spa/features/admin/principals/principal-state/principal-state.set-principal-roles.cs:44 `ActivePrincipalId`, tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-chat-upstream-fixture.cs:38 `userId`, tests/container-apps/web/web-spa-integration-tests/features/admin/principal-state-tests.cs:20 `PrincipalId`, tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs:225 `PrincipalId`, tests/container-apps/web/web-spa-integration-tests/features/identity/credentials-spa-test-application.cs:70 `UserId`
- **RoleId** (39): source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:119 `RoleId`, source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:121 `roleId`, source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:74 `RoleIds`, source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:90 `roleIds`, source/container-apps/web/features/admin/principals/i-principal-role-store-application.cs:32 `roleIds`, source/container-apps/web/features/admin/principals/in-memory-principal-role-store-application.cs:39 `roleIds`, source/container-apps/web/features/admin/principals/list-principals/list-principals-contracts.cs:107 `roleIds`, source/container-apps/web/features/admin/principals/list-principals/list-principals-contracts.cs:95 `RoleIds`, source/container-apps/web/features/admin/principals/principal-role-assignment-infrastructure.cs:19 `RoleId`, source/container-apps/web/features/admin/principals/set-principal-roles/set-principal-roles-contracts.cs:38 `RoleIds`, source/container-apps/web/features/admin/principals/set-principal-roles/set-principal-roles-contracts.cs:56 `RoleIds`, source/container-apps/web/features/admin/principals/set-principal-roles/set-principal-roles-contracts.cs:58 `roleIds`, source/container-apps/web/features/admin/principals/set-principal-roles/set-principal-roles-handler-application.cs:90 `proposedStoredRoleIds`, source/container-apps/web/features/admin/roles/in-memory-role-agent-scope-store-application.cs:25 `roleId`, source/container-apps/web/features/admin/roles/in-memory-role-agent-scope-store-application.cs:33 `roleIds`, source/container-apps/web/features/admin/roles/in-memory-role-permission-store-application.cs:26 `roleId`, source/container-apps/web/features/admin/roles/product-role-seed-application.cs:25 `Id`, source/container-apps/web/features/admin/roles/role-ids-contracts.cs:31 `roleId`, source/container-apps/web/features/authorization/permission-ids-contracts.cs:126 `roleId`, source/container-apps/web/features/authorization/permission-ids-contracts.cs:133 `roleId`, source/container-apps/web/features/identity/get-current-session/get-current-session-contracts.cs:55 `RoleIds`, source/container-apps/web/features/identity/get-current-session/get-current-session-contracts.cs:63 `roleIds`, source/container-apps/web/platform/authorization/admin-lockout-guards-application.cs:25 `roleId`, source/container-apps/web/platform/authorization/admin-lockout-guards-application.cs:66 `roleIds`, source/container-apps/web/platform/authorization/admin-lockout-guards-application.cs:91 `storedRoleIds`, source/container-apps/web/platform/authorization/i-agent-scope-approval-application.cs:24 `roleId`, source/container-apps/web/platform/authorization/i-agent-scope-approval-application.cs:32 `RoleId`, source/container-apps/web/platform/authorization/i-role-agent-scope-store-application.cs:19 `roleId`, source/container-apps/web/platform/authorization/i-role-agent-scope-store-application.cs:23 `roleIds`, source/container-apps/web/platform/authorization/i-role-permission-store-application.cs:20 `roleId`, source/container-apps/web/projects/web-spa/features/admin/roles/role-membership-trees.cs:33 `roleId`, tests/container-apps/web/web-server-integration-tests/features/admin/roles/role-grant-test-extensions.cs:16 `roleId`, tests/container-apps/web/web-server-integration-tests/features/admin/roles/role-grant-test-extensions.cs:23 `roleId`, tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-fixture.cs:140 `roleIds`, tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-fixture.cs:83 `roleIds`, tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs:251 `RoleIds`, tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-detail-dirty-tests.cs:226 `RoleId`, tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-form-save-navigation-tests.cs:212 `roleId`, tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-form-save-navigation-tests.cs:22 `CreatedRoleId`
- **RoleId (probe request id)** (2): tests/container-apps/web/web-server-integration-tests/open-api-delete-request-body-tests.cs:173 `Id`, tests/container-apps/web/web-server-integration-tests/open-api-delete-request-body-tests.cs:198 `Id`

#### Typed id to add (28)

- **AgentConversationId (new, web-spa; the credential issuer mints it)** (9): source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.cs:79 `ConversationId`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.cs:81 `ConversationPrincipalId`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.set-conversation.cs:19 `Id`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.set-conversation.cs:21 `PrincipalId`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.set-conversation.cs:29 `id`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.set-conversation.cs:29 `principalId`, source/container-apps/web/projects/web-spa/features/application/agent/agent-conversation-credential-issuer.cs:26 `principalId`, source/container-apps/web/projects/web-spa/features/application/agent/agent-conversation-credential.cs:17 `Id`, source/container-apps/web/projects/web-spa/features/application/agent/agent-conversation-credential.cs:18 `PrincipalId`
- **TodoItemId (new, web-ids)** (1): source/container-apps/web/features/todo-items/todo-item-dto-contracts.cs:16 `TodoItemId`
- **TodoListId (new, web-ids)** (2): source/container-apps/web/features/todo-items/todo-item-dto-contracts.cs:18 `TodoListId`, source/container-apps/web/features/todo-items/update-todo-item/update-todo-item-contracts.cs:19 `TodoListId`
- **ToolApprovalId (new, web-spa; the WebMCP approval gate mints it)** (9): source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.cs:51 `PendingCallId`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.resolve-approval.cs:21 `CallId`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.resolve-approval.cs:25 `callId`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.show-approval.cs:18 `CallId`, source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.show-approval.cs:24 `callId`, source/container-apps/web/projects/web-spa/features/application/agent/web-mcp-approval-gate.cs:20 `PendingId`, source/container-apps/web/projects/web-spa/features/application/agent/web-mcp-approval-gate.cs:23 `callId`, source/container-apps/web/projects/web-spa/features/application/agent/web-mcp-approval-gate.cs:42 `callId`, source/container-apps/web/projects/web-spa/features/application/agent/web-mcp-dispatcher.cs:337 `callId`
- **test-local [TypedId] for the Entity<TId> fixtures** (7): tests/foundation/foundation-domain-tests/entity-tests.cs:11 `id`, tests/foundation/foundation-domain-tests/entity-tests.cs:16 `id`, tests/foundation/foundation-domain-tests/entity-tests.cs:9 `id`, tests/foundation/foundation-infrastructure-tests/aggregate-db-context-tests.cs:162 `id`, tests/foundation/foundation-infrastructure-tests/aggregate-db-context-tests.cs:208 `Id`, tests/foundation/foundation-infrastructure-tests/aggregate-db-context-tests.cs:314 `id`, tests/foundation/foundation-infrastructure-tests/aggregate-db-context-tests.cs:347 `id`

#### External id, marked [ExternalId(reason)] (62)

- **Entra object id (oid claim, Entra mints it)** (13): source/container-apps/web/features/identity/entra-id-token-claims-application.cs:23 `ObjectId`, source/libraries/timewarp-identity/credentials/entra-account-handle.cs:21 `objectId`, source/libraries/timewarp-identity/credentials/entra-account-handle.cs:27 `objectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-bootstrap-tests.cs:199 `objectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-fixture.cs:133 `objectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs:183 `objectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-rejection-tests.cs:107 `objectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-id-token-claims-tests.cs:15 `ObjectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs:206 `TokenObjectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs:214 `tokenObjectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs:22 `ObjectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-fixture.cs:13 `objectId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-fixture.cs:24 `objectId`
- **Entra tenant id (Microsoft Entra mints it)** (46): source/container-apps/web/features/identity/entra-authentication-options-application.cs:49 `HomeTenantId`, source/container-apps/web/features/identity/entra-id-token-claims-application.cs:22 `TenantId`, source/container-apps/web/features/identity/entra-issuer-validator-server.cs:46 `tenantId`, source/container-apps/web/features/identity/i-entra-sign-in-policy-application.cs:21 `tenantId`, source/container-apps/web/features/identity/site-settings-entra-sign-in-policy-application.cs:35 `tenantId`, source/container-apps/web/features/settings/authentication-wiring-application.cs:18 `HomeTenantId`, source/container-apps/web/features/settings/entra-tenant-label-contracts.cs:21 `tenantId`, source/container-apps/web/features/settings/get-site-settings/get-site-settings-contracts.cs:62 `ConfigurationHomeTenantId`, source/container-apps/web/features/settings/get-site-settings/get-site-settings-contracts.cs:78 `configurationHomeTenantId`, source/container-apps/web/features/settings/resolve-entra-tenant/resolve-entra-tenant-contracts.cs:56 `TenantId`, source/container-apps/web/features/settings/resolve-entra-tenant/resolve-entra-tenant-contracts.cs:60 `tenantId`, source/libraries/timewarp-identity/credentials/entra-account-handle.cs:21 `tenantId`, source/libraries/timewarp-identity/credentials/entra-account-handle.cs:27 `tenantId`, source/libraries/timewarp-identity/credentials/entra-issuer-material.cs:16 `tenantId`, source/libraries/timewarp-identity/settings/entra-accepted-tenant.cs:16 `TenantId`, source/libraries/timewarp-identity/settings/entra-accepted-tenant.cs:18 `tenantId`, source/libraries/timewarp-identity/settings/entra-issuer.cs:21 `tenantId`, source/libraries/timewarp-identity/settings/entra-tenant-ids.cs:117 `tenantIds`, source/libraries/timewarp-identity/settings/entra-tenant-lookup-result.cs:17 `tenantId`, source/libraries/timewarp-identity/settings/entra-tenant-lookup-result.cs:31 `TenantId`, source/libraries/timewarp-identity/settings/entra-tenant-lookup-result.cs:39 `tenantId`, source/libraries/timewarp-identity/settings/site-settings.cs:169 `homeTenantId`, source/libraries/timewarp-identity/settings/site-settings.cs:169 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-bootstrap-tests.cs:198 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-fixture.cs:132 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-fixture.cs:22 `TrustedTenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-fixture.cs:23 `UntrustedTenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs:182 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-rejection-tests.cs:106 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-id-token-claims-tests.cs:14 `TenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-issuer-validator-tests.cs:14 `TenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-issuer-validator-tests.cs:81 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-issuer-validator-tests.cs:88 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs:205 `TenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs:21 `TrustedTenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs:213 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-scheme-registration-tests.cs:171 `tenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-fixture.cs:10 `TrustedTenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-fixture.cs:39 `homeTenantId`, tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-fixture.cs:47 `homeTenantId`, tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-seed-on-read-tests.cs:23 `HomeTenantId`, tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-seed-on-read-tests.cs:24 `OtherTenantId`, tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs:25 `TenantId`, tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs:287 `homeTenantId`, tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-tenant-lookup-tests.cs:19 `TenantId`, tests/libraries/timewarp-identity-tests/entra-tenant-resolver-tests.cs:299 `tenantId`
- **analytics correlation token (no entity behind it)** (3): source/container-apps/web/features/analytics/track-event/track-event-contracts.cs:33 `CorrelationId`, source/container-apps/web/projects/web-spa/features/analytics/analytics-state/analytics-state.cs:18 `CorrelationId`, source/container-apps/web/projects/web-spa/features/analytics/analytics-state/analytics-state.debug.cs:15 `correlationId`

#### Co-located Jaribu tests (web-jaribu-tests, outside the .slnx) (34)

- **PrincipalId** (4): agent-chat/user-xai-api-key-harness-tests.cs:52 `principalId`, :71 `userId`; profile/get-profile/get-profile-tests.cs:364 `userId`; profile/update-profile/update-profile-tests.cs:380 `userId`
- **FeedbackAttachmentId** (11): feedback/feedback-attachment-world-tests.cs:79, 85, 93, 103, 111 `attachmentId`; :117, 121, 126, 164 `attachmentIds`
- **FeedbackItemId** (6): feedback/feedback-triage-world-tests.cs:191, 195, 199, 203, 207, 211 `id`
- **RoleId** (5): platform/authorization/agent-scope-approval-tests.cs:110 `roleId`, :119 `EffectiveRoleIds`, :121 `effectiveRoleIds`; platform/authorization/permission-evaluator-fakes-tests.cs:49, 56 `roleId`
- **External (Entra tenant id)** (10): identity/entra-sign-in-policy-tests.cs:200 `acceptedTenantIds`; settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs:301, 325, 336, 363, 376, 382, 388, 391 `homeTenantId`; settings/resolve-entra-tenant/resolve-entra-tenant-tests.cs:42 `TenantId`

#### Removed (1)

- **ICurrentUserService.UserId: the interface is unused (no scheme emits its claim), so it is deleted** (1): source/foundation/foundation-application/abstractions/i-current-user-service.cs:13 `UserId`



- Task 571 adds the shared ids project and the typed-id route segment
  (`{CredentialId:CredentialId}`). Both are needed before a contract or the SPA can name most
  of these ids.
- The 114-file count is a text search, not a compile. It includes the external ids and the
  `FeedbackItemId` and `RoleId` members that 571 converts.
- If the conversion is too large for one pull request, stop after the sorted list and say in
  `## Notes` how it splits by slice. Do not land the rule as a suggestion to get around that.

why: Steven 2026-12-06 "yes file it, depends on 571", after asking "are we checking that all
IDs are typed IDs?"

### Decisions made while converting

- **Route segments.** Generated code is exempt, but `{XId:guid}` in `[ApiRoute]` generates a Guid
  member, so TWA0056 also checks the route text. Every such segment now names its typed id
  (`{PrincipalId:PrincipalId}`, `{AgentHumanLinkId:AgentHumanLinkId}`,
  `{FeedbackAttachmentId:FeedbackAttachmentId}`, `{TodoItemId:TodoItemId}`).
- **SPA page routes stay `{X:Guid}`.** The Blazor router binds route values only to its own types,
  and the page generator emits the Guid `[Parameter]`. Pages convert with `X.From` at the edge.
- **Wire names.** TWA0023 wants members named for their type, so `LinkId` became
  `AgentHumanLinkId` and `AttachmentId` became `FeedbackAttachmentId` (JSON member names and route
  parameter names follow). Values on the wire are unchanged Guid strings. We own both ends.
- **RoleIds constants** are `RoleId` values (`MemberRoleId`, `OperatorRoleId`, …), so platform
  authorization ports take `RoleId` (TWA0009 is same-assembly only; RoleId is in web-ids).
- **web-domain references timewarp-identity** for `PrincipalId` on feedback and link roots.
- **SPA-only ids** `WebMcpCallId` (the WebMCP approval gate mints it) and `AgentConversationId`
  live in web-spa; they never reach the wire.
- **ICurrentUserService removed** with its implementation and `CommonInfrastructureModule`: nothing
  read it, and the claim it read is never issued. Its `UserId` was a hit.
- **[TypedId] keeps the declared accessibility** (generator change), so the foundation test
  fixtures declare `internal` ids without suppressing CA1515.
- **No EF model change**: `dotnet ef migrations has-pending-model-changes` reports none; the typed
  ids map to the same uuid columns through `ConfigureTypedIdConventions`.
- **Screenshots** come from the Playwright suites (in-process Web.Server, no AppHost), copied from
  test output into `evidence/`, because a worktree AppHost shares the master user-secrets id.

## Learnings

The implementer restatement matches the task. It names method and constructor parameters where the task says "parameter", and record positional parameters where the task says "record parameter"; the analyzer checks those, plus delegate invoke. Route-segment and Razor `@code` checks are additions recorded in Notes, so a handwritten `{…Id:guid}` is not hidden by the generated-code exemption. No misread.

## Parked

2026-12-06 at merge: PR #770 CI is red; refusing merge. check 'ci (integration)' (run 47695361583) concluded failure; check 'ci' (run 47695361583) concluded failure.

No failing command output.
