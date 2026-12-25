# RR-slices-12 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-12 against the review standard, the finding's evidence, and the cited code.

The finding claims unused attachment link methods and unused todo contracts. I'll read those types and search the master tree for callers.

RR-slices-12 Revise

The to-do half holds. The attachment half does not: `Link` and `Unlink` are a different rule set from the store, and deleting them drops the only empty-id check.

**Corrected claim.** Opportunity. The to-do slice has no server behavior, and every generated app still ships it.

Trigger (produced). `source/container-apps/web/features/todo-items/` is template content. `.template.config/template.json` does not exclude it. Create, update, and delete carry `[ClientOnlyContract("Todo items are a client demo; the server slice awaits the feature's finish-vs-delete decision.")]`. `GeneratedIngressRoutes_Given_.WebServerApiRoutePrefixes_Should_CoverIdentityAndHello` requires that `api/todo-items` stay out of the ingress list (`tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs:411`).

Evidence. The folder is five contracts, `TodoItemDto`, the scratch type `Joe` in that same file, and `TodoItemId` and `TodoListId`. There is no handler. `GetTodoItemById` and `SearchTodoItems` are empty stubs whose only text is their own file. `DeleteTodoItem` has a route and a validator and no other reference. `UpdateTodoItem.Command` is created by `TodoItemForm.razor:6-13`, which has a validation summary and no fields. The Save button in `TodoItemFormContainer.razor:17` has no click handler. `CreateTodoItem` is also the body in `api-service-body-casing-tests.cs:27` and `:44`. Its Purpose calls it the write-command sample, and the get and search Design regions point at that shape. The developer pages `/todoitems` and `/todoitems/{TodoItemId:Guid}` only render a list caption and that empty form. `TodoState` is an empty class. Those pages are the `spa-features` half of the same deletion.

Impact. A generated app has routes and contracts that do not file, load, or save a to-do.

Fix. Take the deletion side of the finish-versus-delete decision. Delete the slice, point the casing test at another command, and remove the to-do pages in the same change so `TodoItemForm.razor` still compiles. The endpoint-centric rule already lives in `tw-web-api-contracts`. The skill's "Add a CreateTodoItem command contract" line is a trigger phrase, so it does not need this type to exist.

**Attachment counterexample.** `FeedbackAttachment.Link` (`feedback-attachment-domain.cs:80-92`) rejects an empty item id and an already-linked row. `Unlink` (`:95-103`) throws unless the row is linked to that id, then clears it. A search of `.Link(` and `.Unlink(` finds one call: `Link_Should_RejectAnEmptyItemId` (`feedback-attachment-tests.cs:55-58`). `Unlink` has none. The filing path never calls either method. `LinkAllOrRollBackAsync` calls `TryLinkAsync` (`submit-feedback-handler-application.cs:192-193`), and rollback calls `UnlinkAllAsync` (`:215`). `TryLinkAsync` (`ef-feedback-attachment-store-infrastructure.cs:84-86`) updates a row only when the id, the owner, and a null item id all match, and it writes the given item id with no empty check. The domain Design at `:18-20` records that split. The class model says Create, Link, and Unlink are the domain rules and stay hand-written because Ramani cannot take `FeedbackItemId` as an operation parameter (`feedback-attachments-model.cs:7-9`). Deleting `Link` and its test removes the empty-id rejection. The store does not keep that rule.

ORACLE_RESULT: Done

Status: complete
