# RR-spa-features-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-03 against the review standard, the finding text, and the cited code. Reading those sources first.

The finding names six form sites. I'll read those methods and the save handlers they call.

The line numbers still point at those handlers. Next I’ll check whether a failed save throws, and whether each form really drops the draft.

RR-spa-features-03 Revise

Corrected claim: Violation. A refused save, and a transport error the handler throws, discards the open draft on the profile form, the role edit form, the agent-grant editor, and the passkey nickname form. Clearing the chat target discards unsaved endpoint and model edits when the person answers No or the clear does not succeed. The API key field stays.

Trigger, produced. Profile `HandleValidSubmit` (`ProfilePage.razor:147-151`) and role edit `HandleValidSubmit` (`RoleEditForm.razor:67-74`) copy the stored snapshot after `await`, with no success check. `UpdateProfile` and `UpdateRole` replace that snapshot only in `HandleSuccess` (`profile-state.update-profile.cs:55-68`, `role-state.update-role.cs:62-88`). `DefaultApiHandler.HandleError` publishes the problem and returns (`default-api-handler.cs:37-38`). `HttpApiService.GetResponse` turns a non-success status into `SharedProblemDetails` and catches only `OperationCanceledException` (`http-api-service.cs:77-89`). Any other transport exception leaves `ApiHandler` (`api-handler.cs:87-90`). `program.cs:181-194` leaves `UseStateTransactionBehavior` at its default true and `RethrowHandlerExceptions` at its default false (`timewarp-state-options.cs:35-37` in TimeWarp.State 12.0.0-beta.26). `StateTransactionBehavior` restores the pre-action clone, publishes `ExceptionNotification`, and returns (`state-transaction-behavior.cs:110-169`), so the page still copies. A 499 is not shown (`notification-state.problem-details-notification-handler.cs:32-34`). Other refusals and thrown errors show a bar. The profile `Section` loads on fetch, so the save itself does not remount the form. The copy is what puts the fields back. Role edit Design records that result (`RoleEditForm.razor:14-15`) and gives no reason. Create role's Design keeps the draft (`RoleForm.razor:14-20`).

The grant editor sets `EditingGrantId = null` before `SetGrant` (`AgentLinksPage.razor:87-91`). The editor renders only while that id matches (`AgentLinksPage.razor:217`). `HandleSuccess` is the only writer of the new grant (`agent-links-state.set-grant.cs:64-80`). "Change grant" calls `BeginEditGrant`, which loads the stored row (`AgentLinksPage.razor:56-61`). The passkey form sets `ShowNicknameForm = false` before `RenameCredential` (`AddPasskeyPrompt.razor:90-98`). The form renders only when that flag is set (`AddPasskeyPrompt.razor:42-43`). `PendingNicknameCredentialId` is cleared only in `HandleSuccess` (`credentials-state.rename-credential.cs:63-71`), and nothing turns the flag back on.

`ClearAsync` and `ClearKeyAsync` always call `AcceptTarget` (`AiPage.razor:501-505`, `ProfilePage.razor:182-185`). That writes the stored endpoint and model (`AiPage.razor:262-266`, `ProfilePage.razor:87-91`) and does not touch the API key. No returns from `ConfirmAsync` with no request and no notification (`api-handler.cs:61`, `chat-target-state.clear-chat-target.cs:48-58`). `SaveFailed` stays false. An HTTP problem sets `SaveFailed` (`chat-target-state.clear-chat-target.cs:76-79`) and the page still accepts. A thrown error rolls that flag back, then the page still accepts.

These paths keep the draft on an HTTP problem: AI `SaveAsync` checks `SaveFailed` (`AiPage.razor:484-491`), create role compares `LastCreatedRoleId` with a page-local before value (`RoleForm.razor:37-46`), and both reply boxes clear only when `LastReplySucceeded` is true (`FeedbackItemPage.razor:33-38`, `FeedbackAdminItemPage.razor:83-86`; set false in `GetRequest` and true in `HandleSuccess`, `feedback-state.reply-as-filer.cs:53-63`). Create role's compare also keeps the draft when the pipeline swallows a throw, because the id rolls back to the captured value. `SaveFailed` and a sticky `LastReplySucceeded` do not. After a thrown error, rollback restores the pre-action flag, so a false `SaveFailed` still accepts, and a prior true `LastReplySucceeded` still clears.

Impact: profile and role show an error and restore every edited field. The grant editor and the nickname form close, and the same draft cannot be submitted again. Clear on No shows no error and restores endpoint and model. Clear on failure shows an error and restores those two fields. The API key stays.

Remedy: copy or close only after a success mutation that `HandleSuccess` committed, compared with a value the page captured before `await` (the create-role id check). A `SaveFailed` bit set only in `HandleError`, which is what the chat-target save uses, misses No and is rolled back on a throw, so the page still copies. `ClearDeclined` is the No signal and is rolled back on a throw as well. Recurrence: the generated dispatch result reports success, skip, and failure, including when `Send` swallows the handler exception.

ORACLE_RESULT: Done

Status: complete
