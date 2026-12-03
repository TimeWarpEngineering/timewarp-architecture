# Round 4 — general
**Date:** 2026-12-04
**Scope reviewed:** CI fix commits `1c02219c5` and `477f34d37` against `7f2bc871c`
(`open-api-typed-id.cs`, `common-server-module.cs`, `principal-id.cs`, `credential-id.cs`), plus
the OpenAPI text that the round-1 `///` strip removed from the other foundation and library
types a web contract reaches.

## Summary

The CI fix is correct for what it covers. `OpenApiTypedId` now copies a struct's
`DescriptionAttribute` onto the typed-id schema (and the nullable form). PrincipalId and
CredentialId carry the old summary text as `[Description]`. The Design regions in both id files
and in `open-api-typed-id.cs` / `common-server-module.cs` say where the text comes from. The test
`open-api-typed-id-tests.cs` is unchanged, so the check was not weakened. The recorded gates
(build, the targeted test class, audit) cover this delta.

The fix restores only the two descriptions a test pins. The same cause, `///` summaries removed
with nothing in their place, dropped other text from the published web OpenAPI document. That
gap is Issue 1.

No `[Description]` exists on any property in `source/`, so the transformer's overwrite of
`schema.Description` cannot clobber a property-level `[Description]` today. Not a finding.

## Issues

### Issue 1 — Severity: bug
- File: `source/libraries/timewarp-identity/**` (credentials/authenticator-attachment.cs,
  credentials/credential-type.cs, credentials/registered-with.cs, principals/principal-kind.cs,
  principals/trust-tier.cs, settings/entra-accepted-tenant.cs,
  settings/entra-tenant-acceptance-mode.cs, settings/passkey-prompt-mode.cs,
  settings/xai-byok-mode.cs); `source/foundation/foundation-contracts/base/list-response.cs:20`
- Description: The web OpenAPI document published a description for nine more TimeWarp.Identity
  component schemas (AuthenticatorAttachment, CredentialType, EntraAcceptedTenant,
  EntraTenantAcceptanceMode, PasskeyPromptMode, PrincipalKind, RegisteredWith plus its
  `attachment`, `browser`, `os`, `isUnknown` properties, TrustTier, XaiByokMode). It also published
  `totalCount` and `items` property descriptions on the GetRoles, ListPrincipals, and ListFeedback
  responses, from `ListResponse<T>`. Evidence: the task-458 snapshot
  `kanban/done/458-…/review/openapi-v1.snapshot.json` has each of these descriptions. Every one
  came from a `///` summary this task removed (`git diff 1f04aa6fc HEAD` shows 2–10 removed `///`
  lines in each file), and none of the files has a `[Description]`. So those descriptions are no
  longer in the document. The task decision says text a tool consumes lives in an attribute, the
  Goal says behavior does not change, and the CI fix already chose `[Description]` for
  PrincipalId and CredentialId. The other types were left without it only because no test pins
  them. Sibling 562-002 cannot recover this text: its "move the text" step moves `///` that still
  exists, and its before/after document comparison will start from a document that has already
  lost these descriptions.
- Suggestion: Put the removed summary text (cleaned of `<see cref>` markup) into
  `[System.ComponentModel.Description]` on each of those types, on the `RegisteredWith`
  properties, and on `ListResponse<T>.TotalCount` and `Items`. Make sure each one reaches the
  document. Either generalize the copy in a schema transformer from typed ids to any type with a
  `DescriptionAttribute`, or confirm that ASP.NET OpenAPI applies a type-level or property-level
  `[Description]` by itself and state which path applies in Design. Extend
  `open-api-typed-id-tests.cs`, or add a sibling OpenAPI test, so a library component that had a
  description keeps one, with at least one enum, one record, and one `ListResponse` property
  pinned. Record the build and that test in `## Results`.
- Status: open
