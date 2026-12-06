# Evidence for task 573

Captured by the web-spa Playwright suites (in-process Web.Server, InteractiveWebAssembly, Chrome
virtual-authenticator passkey sign-in; the first account is Administrator), copied from
`tests/container-apps/web/web-spa-playwright-tests/bin/Release/net11.0/playwright-screenshots/`.
No AppHost was started: worktree AppHosts share the master user-secrets id. Each file is named
for the touched component it shows. `feedback-body.png` and `feedback-item-page.png` are the same
capture, because the item page renders the FeedbackBody composite.

- evidence/principal-detail-page.png route /Admin/Principals/{PrincipalId} principal Administrator (first passkey account) look at PrincipalDetailPage loading by the Guid route and its role list (RoleId, PrincipalId)
- evidence/role-detail-page.png route /Admin/Roles/{RoleId} principal Administrator (first passkey account) look at RoleDetailPage loading the role by its RoleId with name, description and permission tree
- evidence/feedback-admin-item-page.png route /Admin/Feedback/{FeedbackItemId} principal Administrator (first passkey account) look at FeedbackAdminItemPage opened once per FeedbackItemId, owner link and attachments (FeedbackAttachmentId)
- evidence/feedback-owner-link.png route /Admin/Feedback principal Administrator (first passkey account) look at the owner name column rendered by FeedbackOwnerLink (PrincipalId)
- evidence/feedback-item-page.png route /Feedback/{FeedbackItemId} principal filer passkey account look at FeedbackItemPage with the item title as the heading, labeled Receipt (FeedbackItemId), Kind, Status and Permalink, and the attachment (FeedbackAttachmentId)
- evidence/feedback-body.png route /Feedback/{FeedbackItemId} principal filer passkey account look at the FeedbackBody composite: item text and attachment thumbnails (FeedbackAttachmentId)
- evidence/feedback-list-page.png route /Feedback principal filer passkey account look at FeedbackListPage filing form with an uploaded attachment preview (FeedbackAttachmentId)
- evidence/authentication-page.png route /Admin/Authentication principal Administrator (first passkey account) look at AuthenticationPage Entra tenant list (ExternalId tenant ids)
- evidence/agent-links-page.png route /AgentLinks principal Administrator (first passkey account) look at AgentLinksPage account id (PrincipalId) and the empty links list (AgentHumanLinkId)
- evidence/agent-ask.png route / (Ask panel open) principal Administrator (first passkey account) look at the AgentAsk panel empty state (AgentConversationId)
- evidence/web-mcp-agent-surface.png route / principal Administrator (first passkey account) look at the shell with WebMcpAgentSurface registered (WebMcpCallId)
