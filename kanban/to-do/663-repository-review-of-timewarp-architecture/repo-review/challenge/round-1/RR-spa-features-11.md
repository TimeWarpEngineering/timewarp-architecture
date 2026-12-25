# RR-spa-features-11 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-11 against the review standard, the finding, and the cited code. Reading those sources first.

The finding says three list pages treat a failed load as an empty list. I'll read those pages and how their states record failure.

RR-spa-features-11 Revise

The empty-list paint is real only when that list has never loaded successfully. The written trigger ("one failed request") and the impact ("the error bar is temporary") do not match the code.

A problem response becomes `SharedProblemDetails` (`http-api-service.cs:77-79`) and `DefaultApiHandler.HandleError` only publishes `ProblemDetailsNotification` (`default-api-handler.cs:37-38`). None of these three success paths run, so the store stays at its initial snapshot:

- `AgentLinksPage.razor:180` branches only on `AgentLinksState.Items.Count == 0`. `Items` starts as `[]` (`agent-links-state.cs:16`) and is assigned only in `HandleSuccess` (`agent-links-state.fetch.cs:37`). A failed first fetch renders "No agent links yet."
- `FeedbackListPage.razor:523` does the same with `FeedbackState.Items`. `FilingsLoaded` is set only on success (`feedback-state.list-my-feedback.cs:62`). The Design says an empty `Items` list is also the state before that response (`feedback-state.cs:8-9`). The page never reads `FilingsLoaded`, so a failed first fetch renders "No feedback filed yet". `LoadError` belongs to the item page, not this list.
- `RolesListPage.razor:50` iterates `RoleState.RoleList ?? []`. `RoleList` is null until `OnGetRolesLoaded` (`role-state.cs:5-6`, `role-state.get-roles.cs:16-18`). The generated handler's `HandleError` stays the toast (`contract-state-emitter.cs:14`). A failed first fetch is an empty table body, the same table as zero roles. `Section` shows a spinner only while the action is active (`Section.razor:45-50`), then reveals that body.

Counterexample: open the page again after a successful load and the new request fails. All three handlers leave the previous rows in place, so the page shows that list, not an empty one.

The shell error bar is not auto-dismissed. `NotificationState` sets `AutoDismissAt` only for Success; every other bar stays until `DismissMessage` or a route change (`notification-state.cs:21-23` and `111-112`). The empty copy remains after the person dismisses the bar. Admin feedback and principals do record `ListLoadError` and render it instead of the grid (`feedback-admin-state.fetch-feedback-list.cs:56-60`, `FeedbackAdminListPage.razor:169-171`, `PrincipalsPage.razor:92-94`).

Corrected claim: Violation. When agent links, my feedback, or roles have never loaded, a failed load is shown as an empty list. Trigger: produced — open that page while the list request returns a problem and the store is still the initial snapshot. Impact: the page says "No agent links yet." or "No feedback filed yet", or shows an empty roles table; after the person dismisses the shell error bar, that empty UI is what remains, so agent links can be read as no agent having access. Fix: record the failure, and when no successful snapshot exists show that error instead of the empty copy. On a later failure, keep the rows and show the error. Do not clear a loaded list the way the filtered admin grids do. Recurrence: a list result with not-loaded, failed, and loaded, so a page cannot treat a missing snapshot as zero rows.

Status: complete
