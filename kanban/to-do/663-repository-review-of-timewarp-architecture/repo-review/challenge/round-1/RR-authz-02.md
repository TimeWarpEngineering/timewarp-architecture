# RR-authz-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-02 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The resolver falls through on a null user target. I need to see whether an unreadable key and a database error both become that null, or whether one of them throws.

RR-authz-02 Revise

The fallthrough is real on current master. The cited lines still do what the finding says. The remedy joins two failures the code already treats differently, and a `ReadAsync` null cannot tell them apart.

Corrected claim: Violation. Under Allow, with no host key, Ask treats a user chat-target row that does not yield a key as if the user had no row, and sends the turn on the site key.

Trigger, produced, unreadable row. The policy is Allow (`ai-byok-mode.cs:18`, `site-settings.cs:72`). `AI:ApiKey` is blank, so the resolver does not return the host tier (`chat-target-resolver-application.cs:161-164`). The site row unprotects to a chat target. The signed-in user has a protected-secret row. `EfProtectedSecretStore.UnprotectAsync` returns null on a purpose mismatch (`ef-protected-secret-store-infrastructure.cs:109-111`) and on `CryptographicException` (`:118-121`). `ChatTarget.FromPayload` returns null when the plaintext is not a chat target (`chat-target-application.cs:58-83`). `UserChatTarget.ReadAsync` returns that null (`user-chat-target-application.cs:261-265`). The decrypt failure never throws, so the `IsStorageFailure` catch does not run. The resolver then uses `ISiteChatTarget.ResolveAsync` and returns `ChatTargetOrigin.Site` (`chat-target-resolver-application.cs:171-187`).

Trigger, produced, storage failure, narrower. A throw that matches `IsStorageFailure` (`user-chat-target-application.cs:267-270`, `:308-331`) also returns null. The resolver takes the site key only when that later site read succeeds. The same failure on the site read returns null (`site-chat-target-application.cs:157-166`). `IsConfiguredAsync` is then false, and `CompleteAgentChat` returns `NotConfigured` (`complete-agent-chat-handler-application.cs:69-71`). No transcript is sent.

A set host key returns `ChatTargetOrigin.Host` before the user read. Required returns `None` when the user read is null (`chat-target-resolver-application.cs:179-181`). Off does not read the user row. `UseFakeUpstream` in Development or Testing returns before the resolver (`ai-chat-upstream-server.cs:104-106`).

Impact. `AiChatMapping.ToMessages` sends the transcript and turn images, including an attached screenshot, as `DataContent` (`ai-chat-mapping-server.cs:48-50`) to the endpoint of the resolved key. The completion response is text and tool calls (`complete-agent-chat-contracts.cs:127-133`). Ask shows a target banner only when the host target won (`AgentAsk.razor:608-612`). Profile shows "The stored key cannot be read. Paste a new one." when status reports `NeedsReplacement` (`ProfilePage.razor:364-366`). A one-request storage failure does not leave that status set.

Intent. The resolver Design uses the site row only when the user has none, and treats an unreadable mode as Required because Allow would bill the site (`chat-target-resolver-application.cs:12-16`). Task 399 records Allow as the user key, then the site key, and records that rule only for the mode read. `GetStatusAsync` already separates no row from a row that does not unprotect (`user-chat-target-application.cs:117-125`). An unreadable site key resolves to null (`site-chat-target-tests.cs:178-193`). `Row_That_Is_Not_A_Chat_Target_Needs_Replacement_And_Is_Not_Used` runs under Required, so it never reaches the site tier (`user-chat-target-tests.cs:317-337`).

Fix. Keep the two failures separate. `UnprotectAsync` returns null both when the row is absent and when it cannot be opened, so `ReadAsync` has to `FindAsync` first, as `GetStatusAsync` does, or `UnprotectAsync` has to return a closed result. The resolver uses the site key only when no row exists. A row that does not yield a `ChatTarget` resolves to no target, and the turn says to replace the key on Profile. The Allow missing-key sentence still offers a site key (`ai-byok-copy-application.cs:27-28`), so that sentence stays on the no-row path. A storage failure stays a 503 `StorageFailed` (`chat-target-problems-application.cs:42-46`). `GetStatusAsync` calls `ReadAsync` and today turns a swallowed storage failure into `NeedsReplacement`; that call has to keep the 503.

Recurrence. One resolver test: Allow, no host key, a readable site key, and a user row whose payload is not a chat target, expecting `ChatTargetOrigin.None`. One more: the user read throws a storage failure, the site read succeeds, expecting no site key and `StorageFailed`.

Status: complete
