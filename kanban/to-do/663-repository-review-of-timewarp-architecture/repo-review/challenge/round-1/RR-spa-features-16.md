# RR-spa-features-16 by grok-4.7 (reviewer-grok)

I'll judge RR-spa-features-16 against the review standard, the finding's evidence, and the cited code.

The finding claims duplicated state and form code. I'll compare the cited chat-target, settings, and page files in the master tree.

RR-spa-features-16 Revise

Independence: different model (raiser claude-opus-5-6, challenger grok-4.7). Read on master. Locations `AiPage.razor:294` and `site-settings-state.cs:74` still match.

**Corrected claim.** Opportunity. One snapshot-merge decision is written five times, and the profile page does not use it.

- `AiPage.razor` `AcceptScopeMode` (294), `AcceptScopeText` (320), `AcceptAssistant` (348), and `AcceptByok` (371) share one decision: an unchanged field and version returns; a clean form replaces the command; a dirty form whose edited field is unchanged copies the new version. `AuthenticationPage.razor` `AcceptPolicy` (304) is the fifth and also applies the tenant lookup. `AcceptScopeText` assigns `ShownScopeText` before it stores the source. `ProfilePage.razor` `CopyCommandFromProfile` (135) runs on load, Cancel, and its own Save.
- Trigger: produced. RR-spa-features-04. The Authentication and AI pages merge a newer snapshot into an open form. The profile page does not, so the next Save writes the old values back.
- Impact: a correction of that decision is repeated four times on the AI page and once on the Authentication page, and the profile page can miss it.
- Fix: one helper for that decision, called from those five methods and from the profile page. Leave `ShownScopeText` and `ApplyLookup` at the call sites.
- Recurrence: that helper, plus the page test RR-spa-features-04 already names.

**What does not survive.**

The two chat-target states are different status models. `IChatTargetStatus` carries `ManagedByHost`, `SetAt`, `SetByPrincipalId`, and `SetupHint`. `IUserChatTargetStatus` carries `Visible`, `AiByokMode`, `SupersededByHost`, `HostEndpoint`, and `HostModel`. Set and list handlers match after renaming, apart from the contract and the palette sentence (`Admin → AI` versus `Profile`). Clear also differs in visibility (`public` versus `internal`) and in the confirm strings. The states live in `Features.Admin.Ai` and `Features.Profiles`. One state with a scope parameter would collapse those contracts. Both clear paths still call `AcceptTarget` after the action (`AiPage.razor` `ClearAsync`, `ProfilePage.razor` `ClearKeyAsync`), so this pair has not diverged the way the trigger describes.

The five single-field saves (`UpdateAssistantName`, `UpdateAiByokMode`, `UpdateAssistantScopeMode`, `UpdateAssistantScopeInstructions`, `UpdateAssistantEnabled`) already call `ReviseSiteSettings` (`site-settings-state.cs:74`) with one field and `Version`. What remains is the contract, the failure flag, and the success sentence. `UpdateSiteSettings` is a sixth save and also clears the tenant lookup. `GetSiteSettings.Response` is a sealed class (`get-site-settings-contracts.cs:49`) whose `Version` is get-only (line 65). The state Design says each save replaces the instance so a page that holds the previous one sees the change. A `with` expression does not apply.

`ListAgentHumanLinks.LinkSummary` is a class (`list-agent-human-links-contracts.cs:29`). Approve, deny, and revoke construct it with four arguments (`agent-links-state.approve.cs:53` and the deny and revoke copies), so the grant fields and `LastDelegatedUseAt` take the constructor defaults. The grant block renders only when `Status == "Approved"`. The SPA approve command sends only the link id, and the server then clears the grant (`approve-agent-human-link-handler-application.cs:73`). A grant can be stored only on an approved link (`agent-human-link-domain.cs:92`). Revoke clears the grant on the server and leaves the row non-Approved, so the page hides that block. The defaults match this flow. Set-grant copies the grant fields and `LastDelegatedUseAt`.

`PrincipalDetailPage.razor` and `RoleDetailPage.razor` repeat the same two-set draft, dirty-flag, and dispose shape, on `RoleId` versus permission strings. `FormDraftSession` and `FormDirtyFlip` are already shared. That repetition is real and is outside the helper above.

Status: complete
