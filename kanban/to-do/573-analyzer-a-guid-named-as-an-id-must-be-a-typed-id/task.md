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

- [ ] List every hit and sort it: typed id exists, typed id to add, external id. Put the list
      in `## Notes` before converting
- [ ] Analyzer, its tests, and the `AnalyzerReleases.Unshipped.md` row
- [ ] External-id attribute and its reason check
- [ ] Missing typed ids added in the shared ids project
- [ ] Every hit converted or marked external; no `Guid` shims
- [ ] TWA0033 tightened
- [ ] Skill text
- [ ] `dev build`, `dev template-smoke --matrix`, `dev lint-skills`, `dev check-version`
      (version and pins), `ganda repo audit`

## Depends on

- 571

## Session

- Created: ab81c5d3-52a2-4eb4-a562-0fb64ba2a280 (2026-12-06)

## Notes

- Task 571 adds the shared ids project and the typed-id route segment
  (`{CredentialId:CredentialId}`). Both are needed before a contract or the SPA can name most
  of these ids.
- The 114-file count is a text search, not a compile. It includes the external ids and the
  `FeedbackItemId` and `RoleId` members that 571 converts.
- If the conversion is too large for one pull request, stop after the sorted list and say in
  `## Notes` how it splits by slice. Do not land the rule as a suggestion to get around that.

why: Steven 2026-12-06 "yes file it, depends on 571", after asking "are we checking that all
IDs are typed IDs?"
