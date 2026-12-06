# Ids are typed ids (TWA0056)

An id of ours is a `[TypedId]` struct everywhere: contracts, domain, handlers, stores, the SPA and
tests. **TWA0056** reports a `Guid` or `Guid?` property, field, parameter or record parameter named
`Id` or `…Id`, a `Guid` collection named `…Ids`, and an `[ApiRoute]` segment `{…Id:guid}` (write
`{AgentHumanLinkId:AgentHumanLinkId}` instead). Generated code is exempt; locals and lambda parameters are
not checked.

- Use the id type that exists (`PrincipalId`, `RoleId`, `FeedbackItemId`, …). A concept with no
  id type gets one: `<name>-id-ids.cs` when a contract carries it (`tw-feature-placement`), else
  beside the code that mints it. Convert from `Guid` only at a real edge (a claim, a raw column,
  a Blazor page route `{X:Guid}`) with `X.From(guid)`. No `Guid` overloads or shims.
- A `Guid` another system mints (the Entra tenant and object ids, a correlation token) stays a
  `Guid` and carries `[ExternalId("which system mints it")]` on the member. A blank reason is
  reported. There is no name list and no `.editorconfig` switch.
- The wire form is the Guid string the generated JSON converter writes, so typing an id does not
  change its JSON value.
