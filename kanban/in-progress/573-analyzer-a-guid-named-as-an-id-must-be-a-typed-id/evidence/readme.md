# Evidence for task 573

Captured by the web-spa Playwright suites (in-process Web.Server, InteractiveWebAssembly, Chrome
virtual-authenticator passkey sign-in; the first account is Administrator), copied from
`tests/container-apps/web/web-spa-playwright-tests/bin/Release/net11.0/playwright-screenshots/`.
No AppHost was started: worktree AppHosts share the master user-secrets id.

- evidence/admin-principals-id.png route /Admin/Principals/{PrincipalId} principal Administrator (first passkey account) look at the principal detail page loading by the Guid route and its role list (RoleId, PrincipalId)
- evidence/admin-roles-id.png route /Admin/Roles/{RoleId} principal Administrator (first passkey account) look at the role loaded by its RoleId with name, description and permission tree
- evidence/admin-feedback-id.png route /Admin/Feedback/{FeedbackItemId} principal Administrator (first passkey account) look at the admin item page opened once per FeedbackItemId, owner link and attachments (FeedbackAttachmentId)
- evidence/admin-feedback.png route /Admin/Feedback principal Administrator (first passkey account) look at the owner name column (FeedbackOwnerLink, PrincipalId)
- evidence/feedback-id.png route /Feedback/{FeedbackItemId} principal filer passkey account look at the filed item with its attachment thumbnails (FeedbackBody, FeedbackAttachmentId)
- evidence/feedback.png route /Feedback principal filer passkey account look at the filing form with an uploaded attachment preview (FeedbackListPage, FeedbackAttachmentId)
- evidence/admin-authentication.png route /Admin/Authentication principal Administrator (first passkey account) look at the Entra tenant list (ExternalId tenant ids)
- evidence/agentlinks.png route /AgentLinks principal Administrator (first passkey account) look at the account id (PrincipalId) and the empty links list (AgentHumanLinkId)
- evidence/ask-panel.png route / (Ask panel open) principal Administrator (first passkey account) look at the Ask panel empty state (AgentAsk, AgentConversationId)
- evidence/home-webmcp.png route / principal Administrator (first passkey account) look at the shell with the WebMCP surface registered (WebMcpAgentSurface, WebMcpCallId)
