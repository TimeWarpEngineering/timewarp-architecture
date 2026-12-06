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
- Build is clean (TWA0055 reports nothing because each id has its list), and the touched
  contract, agent and analyzer tests pass.

## Checklist

- [ ] Confirm which typed ids already exist for these entities
- [ ] Convert parameters, contracts, handlers, list-query items
- [ ] Update `[ReferenceableResource]` `IdTypeName` where needed
- [ ] Add a TWA0055 test case proving a Guid→typed-id action is now checked
- [ ] All callers updated (SPA, handlers, CLI, MCP/WebMCP schemas); no Guid shims left
- [ ] Contract serialization round-trip tests and agent tool tests pass

## Notes

Follow-up suggested in PR #762 (task 567).

Typed ids already exist: `CredentialId` (source/libraries/timewarp-identity/credentials/credential-id.cs), `RoleId` (source/container-apps/web/features/admin/roles/role-id-domain.cs) and `FeedbackItemId` (source/container-apps/web/features/feedback/feedback-item-id-domain.cs). The work is moving the agent-visible contracts, handlers, list-query items and SPA state actions (which still take `Guid`) onto them, not creating the types.
- Spec corrected 2026-12-06: removed the "wire format unchanged" requirement; no backward compat in the template (Steve 2026-12-06).

## Results
