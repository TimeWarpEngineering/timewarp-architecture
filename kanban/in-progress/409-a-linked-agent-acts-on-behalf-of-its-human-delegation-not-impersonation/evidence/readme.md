# Evidence, task 409

Captured by `AgentLinkGrant_Given_Wasm.Pages_Should_ShowTheGrant_And_TheLinkedAgent`
(`./bin/dev test tests/container-apps/web/web-spa-playwright-tests/agent-link-grant-playwright-tests.cs`,
in-process web-server over Postgres, WASM SPA, Chromium). `dev run` could not start in this
worktree: another session's AppHost held both launch-profile ports (22124, 15217). The test
signs in with a new virtual passkey (the first account is Administrator), then seeds an approved
link with a grant of `feedback.file.self` that expires in 7 days and was used an hour ago, and
a feedback item that the agent filed and replied to for that human.

- evidence/agent-links.png route /AgentLinks principal first passkey Administrator look at the approved link's Can act for you (feedback.file.self), Grant expires, and Last acted for you rows above Change grant and Revoke; covers AgentLinksPage, AgentLinksPage.razor.cs, AgentLinksPage.razor.css
- evidence/agent-links-grant-editor.png route /AgentLinks principal first passkey Administrator look at the open grant editor: Everything I can do, the per-permission list with feedback.file.self ticked (no credential.manage.self or agent-link.manage.self offered), the Expiry select on Keep, and Save grant, Remove grant, Cancel; covers AgentLinksPage, AgentLinksPage.razor.css
- evidence/feedback-item.png route /Feedback/{id} principal first passkey Administrator (the filer) look at "Your reply (by a linked agent)" on the reply the agent added; covers FeedbackItemPage, FeedbackItemPage.razor.cs, FeedbackItemPage.razor.css
- evidence/admin-feedback-item.png route /Admin/Feedback/{id} principal first passkey Administrator look at the Filed by row ("Linked agent <id> for the owner") and "Filer reply by linked agent <id> for the author" in Activity; covers FeedbackAdminItemPage, FeedbackAdminItemPage.razor.cs, FeedbackAdminItemPage.razor.css
