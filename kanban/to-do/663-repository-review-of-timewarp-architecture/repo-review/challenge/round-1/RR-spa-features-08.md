# RR-spa-features-08 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-08 against the review standard, the finding's evidence, and the cited code.

The finding names two buttons and a server handler. I'll read those paths and the uniqueness checks they depend on.

RR-spa-features-08 Uphold

Trigger. Produced. Save at `RoleForm.razor:66` and Send reply at `FeedbackItemPage.razor:94-96` stay enabled for the whole request, and neither form is removed while it runs. RolePage has no loading section. The feedback item section loads only `OpenFeedback`, so a reply leaves the button in place. A double click, or a second click before the response returns, runs the handler again. `ApiHandler` holds one semaphore per state only across `GetRequest` and the HTTP call, and releases it before `HandleSuccess` (`api-handler.cs:6-10`, `api-handler.cs:68-76`). The second click therefore waits, then sends. It does not get dropped.

Impact. Each create mints a new id (`role-domain.cs:52-55`). `CreateRole.Command` is `ICommand`, and its Design says a retried create makes a second role (`create-role-contracts.cs:16-17`). Both stores refuse only a repeated id (`in-memory-role-store-application.cs:76-78`, `ef-role-store-infrastructure.cs:70-76`). `Name` is required and not unique (`role-entity-type-configuration.g.cs:24`). The validator only requires non-empty name and description (`role-details-contracts.cs:26-28`). The second action already holds the filled command object: `GetRequest` copies that name after the first response (`role-state.create-role.cs:45-50`). Replacing `Command` on success does not clear that object. Both inserts commit. The same ordering stores a second filer reply. The second `FindAsync` runs after the first commit, `AddFilerReply` assigns the next sequence (`reply-as-filer-handler-application.cs:56`), and the body was copied into the action while `ReplyDraft` was still set (`FeedbackItemPage.razor:33-38`).

Counterexamples. The activity key does refuse two writers that read the same sequence (`feedback-items-model.cs:8-9`, `feedback-activity-domain.cs:7-8`, `ef-feedback-store-infrastructure.cs:192-198` returns false, and the handler answers `Changed()`). One browser never takes that path: the `FeedbackState` semaphore sends the second reply only after the first response. `FormPrefillScope` does not disable submit. The admin reply and note sections are removed while their own actions run (`FeedbackAdminItemPage.razor:216`, `:231`, `Section.razor:45-50`). The membership buttons bind `Disabled` to `IsAnyActive` (`RoleDetailPage.razor:69-73`, `:334`, `:371`).

Remedy. Disabling both buttons while their action is active is the smallest fix, the same one `RoleDetailPage` and the file-feedback button already use. A shared submit control that disables itself from the action type matches that pattern. Removing custom roles is a separate choice under RR-authz-04. The reply button would still need the same disable.

ORACLE_RESULT: Done

Status: complete
