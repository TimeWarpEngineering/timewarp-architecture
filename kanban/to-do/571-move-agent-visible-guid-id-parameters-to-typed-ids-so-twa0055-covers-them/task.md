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
- Serialization on the wire is unchanged (typed ids serialize as the Guid string), so HTTP, CLI
  and MCP callers see no contract change. Verify with the contract round-trip tests.
- TWA0055 now reports on these actions and passes.

## Checklist

- [ ] Confirm which typed ids already exist for these entities
- [ ] Convert parameters, contracts, handlers, list-query items
- [ ] Update `[ReferenceableResource]` `IdTypeName` where needed
- [ ] Add a TWA0055 test case proving a Guid→typed-id action is now checked
- [ ] Contract serialization round-trip tests and agent tool tests pass

## Notes

Follow-up suggested in PR #762 (task 567).

Typed ids already exist: `CredentialId` (source/libraries/timewarp-identity/credentials/credential-id.cs), `RoleId` (source/container-apps/web/features/admin/roles/role-id-domain.cs) and `FeedbackItemId` (source/container-apps/web/features/feedback/feedback-item-id-domain.cs). The work is moving the agent-visible contracts, handlers, list-query items and SPA state actions (which still take `Guid`) onto them, not creating the types.

## Results
