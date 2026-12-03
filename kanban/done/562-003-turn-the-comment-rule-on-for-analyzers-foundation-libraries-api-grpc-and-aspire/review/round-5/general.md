# Round 5 — general
**Date:** 2026-12-04
**Scope reviewed:** fix commit `bc2eaa91c` (implement-fix for M8) against `a3c9e4920`. Product
files: `foundation-contracts/base/list-response.cs`, `foundation-server/common-server-module.cs`,
`foundation-server/open-api-description.cs` (new), `foundation-server/open-api-typed-id.cs`, nine
`timewarp-identity` type files, and
`tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs`.

## Summary

The fix puts the removed summary text back as `[System.ComponentModel.Description]` on the nine
TimeWarp.Identity types, the four RegisteredWith properties, and `ListResponse<T>.TotalCount` and
`Items`, and adds `OpenApiDescription`, a schema transformer that copies a Description attribute
onto a schema that generation left blank (type onto the schema, property onto an inline schema or
onto `x-ref-description` for a `$ref`). Every restored sentence matches the task-458
`openapi-v1.snapshot.json` text; the `items` sentence now says "type T" where the snapshot had
"type ." from the old `<typeparamref>`, which is a correction, not a change in meaning. The new
test pins all nine components, the four RegisteredWith properties, and totalCount and items on
GetRoles, ListPrincipals, and ListFeedback. `## Results` records `dev build`, the targeted test
file (5 tests passed), and `ganda repo audit` for this pass. M8 is fixed. No new findings.

## M8 re-verification

- Text: compared each attribute against the snapshot descriptions for
  `TimeWarpIdentity*` components, `TimeWarpIdentityRegisteredWith.properties`, and
  `GetRoles_Response.totalCount` / `items`. All match (whitespace from the old multi-line summary
  collapsed to single spaces).
- Path: `OpenApiDescription.Register` runs after `OpenApiTypedId` and before `OpenApiOneOf`, as
  its Design says. The property branch writes `x-ref-description` when the schema carries
  `x-schema-id`, which is how `attachment` (an enum `$ref`) gets its sibling description; the
  test pins that property.
- Coverage: the test asserts every item the round-4 finding listed, more than the restatement's
  "one enum, one record, one ListResponse property".

## Observations (not findings)

- `ApplyProperty` overwrites a property description rather than filling only a blank one. The
  source text is the same attribute ASP.NET reads, so the result does not change.
- Microsoft.AspNetCore.OpenApi already applies a Description attribute during generation, so
  `OpenApiDescription` may be a backstop more than the active path. Its Design says it fills what
  is still blank, and the test pins the document either way.
- The test file's Design region lists AuthenticatorAttachment, RegisteredWith, and GetRoles as
  pinned; the test pins more than that. The sentence is true as written.

## Issues

None.

## Targeted commands

None. Text fidelity was checked with `python3 -I` reading the checked-in task-458 snapshot JSON.
No build, test, or audit was run.
