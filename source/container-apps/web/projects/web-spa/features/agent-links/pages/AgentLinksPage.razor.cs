#region Purpose
// Registers the Agent Links route and authorize policy; markup lives in AgentLinksPage.razor.
#endregion

#region Design
// Human chrome for the optional approve/deny flow (task 205). Agents request links via API, not
// this page. Policy AgentLinkManageSelf is self-service (RolePermissionSeed).
// Task 428: the page also explains the link, shows the signed-in principal id
// (IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType, projected from
// GetCurrentSession), and offers the openssl + curl prompt (AgentLinkOnboardingPrompt).
// Task 431: the prompt lives in AgentLinkPromptModal (opened with ApplicationState.SetActiveModal)
// so the page stays a short read; the list links each agent principal id to
// /Admin/Principals/{id} only when the viewer holds the detail page's policy
// (admin.principals.read) and shows plain text otherwise. Copy buttons dispatch
// AgentLinksState.CopyOnboarding. No AOT client ships with that prompt.
// Task 603: an Approved row shows Revoke. It opens a confirmation block that says what each choice
// does: "Revoke link" ends the handoff only, "Revoke link and the agent's keys" also revokes the
// agent's keys and ends its current tokens (allowed only when no other person approved the agent;
// the server enforces that rule and answers 409 otherwise). The confirming row id is page-local UI
// state, like CredentialList's ConfirmingId, so it stays out of AgentLinksState. Both choices are
// Outline + twe-button-danger (that class recolors outline tokens only), so neither is promoted
// over the other and both read as destructive; Keep is the neutral way out.
// Task 409: an Approved row shows its delegation grant (what the agent can do for you, the
// expiry, and the last time it acted for you) and a "Change grant" editor: "Everything I can do"
// or a chosen set of the viewer's own delegable permissions (their permission claims minus
// DelegationRules.NeverDelegable), and an expiry preset. Save dispatches AgentLinksState.SetGrant;
// "Remove grant" clears it. The editing row and draft are page-local UI state like the revoke
// confirmation. The expiry is a preset list (none, 1, 7, 30 days, or keep the current one) so the
// page needs no date picker; the API accepts any future instant.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

[Page("/AgentLinks", Policy = PermissionIds.AgentLinkManageSelf, Navigable = true, Description = "Manage agent links for the signed-in person.")]
[Nav(NavGroup.Account, Order = 3)]
[Authorize(Policy = PermissionIds.AgentLinkManageSelf)]
partial class AgentLinksPage;
