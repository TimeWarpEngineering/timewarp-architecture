# RR-spa-app-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-app-07 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims the conversation credential only adds refusals. I'll check that claim against the issuer, the authority, and the callers in master.

RR-spa-app-07 Uphold

The credential is an advisory client copy, and its only extra effect is refusal. `AgentConversationCredentialIssuer` (Design, lines 5–8; expiry cap at lines 40–46) copies the scope list and caps expiry at the next UTC midnight, so a mint at 23:50 UTC with the default 12-hour lifetime (`AiChatDefaults.CredentialLifetimeMinutes` is 720) expires in ten minutes. `AgentAsk.IssueConversationAsync` (`AgentAsk.razor:357–360`, `:378–385`) returns when any credential is already stored, including an expired one, and copies every `PermissionIds` claim. `CloseAskPanel` (Design, lines 5–8) keeps that credential. `NewConversation` is what clears it (`agent-surface-state.new-conversation.cs:26–32`).

`AgentConversationAuthority.Denial` (`agent-conversation-authority.cs:34–76`) allows a null credential and, once one is present, refuses on expiry, principal mismatch, or a missing scope. Both drivers call it after the live principal check: WebMCP `page_context` (`web-mcp-dispatcher.cs:102`), catalog actions (`:246`), prefill (`web-mcp-dispatcher.prefill.cs:86`), `navigate` (`agent-navigate.cs:145`), `site_map` (`agent-site-map.cs:152`), and the Ask path (`catalog-agent-functions.cs:203`, `:228`, `:268`, `:398`). `FindOfferedAsync` already re-checks the current principal (`catalog-agent-tool-set.cs:25–28`). The record is not sent on any API call. The issuer and credential Design regions say the same thing: server `[EndpointAuthorize]` is the boundary.

The scope copy does not narrow access. A grant after mint is the produced stale case: `SetPrincipalRoles` calls `NotifySessionChanged` with no reload when the edited principal is the signed-in user (`principal-state.set-principal-roles.cs:68–84`), the panel does not reissue, and the new tool is offered against the fresh session and then refused with `ScopeError`. A revoke is already refused by the live offer check. Sign-in and sign-out use `forceLoad`, so the principal check does not survive an account change. A null credential, the state before Ask is opened, leaves WebMCP unbounded.

The midnight trigger is produced. `WebMcpAgentSurface` stays mounted (`TimeWarpPage.razor:483`) while Ask unmounts when the panel closes (`:498`). Expiry then refuses `page_context`, `navigate`, and the other tools until New conversation. Nothing outside the panel shows that. The open panel does paint "This conversation has expired…" (`AgentAsk.razor:603–605`) and the settings item (`AskSettingsMenu.razor:42–49`), but only on the next render, and neither renews the credential. Task 292 (design section 4; `task.md` results) records that a bad credential refuses both callers, so this stays an Opportunity. Deleting the credential, issuer, checks, stored fields, and settings status removes the refusals. Keeping an Ask-only expiry is the smaller option the finding already allows.

ORACLE_RESULT: Done

Status: complete
