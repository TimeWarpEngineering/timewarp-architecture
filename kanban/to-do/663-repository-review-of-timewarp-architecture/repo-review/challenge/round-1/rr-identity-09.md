# RR-identity-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-09 against the review standard, the finding's evidence, and the cited code.

The finding says the existing-account path skips two sibling policy checks. I'll read those handlers and the policy they cite.

RR-identity-09 Revise

Corrected claim: Opportunity (evidence gap). "I already have an account" issues a session after a passkey without the passkey-audience sign-in check, and attaches the Microsoft 365 credential without a second tenant-acceptance check. "Turn sign-in off" is a different switch, and both completion siblings ignore it.

Trigger (produced). An unknown Microsoft 365 account reaches the choose page only after `EntraSignInMode.BootstrapCreate` accepts the tenant (`entra-ticket-processor-application.cs:154-163`). The HTTP adapter then parks the claims (`entra-ticket-http-server.cs:81`) for 10 minutes (`in-memory-parked-entra-claims-store-infrastructure.cs:16`). `CompleteEntraBootstrapExisting` verifies the passkey, refuses an inactive account (`complete-entra-bootstrap-existing-handler-application.cs:108-111`), consumes the park, calls `AttachEntraToPrincipalAsync`, and issues a session (`:113-127`). That handler never calls `PasskeyAudiencePolicy.SignInProblemAsync`. `AttachToPrincipalAsync` (`entra-account-linker-application.cs:97-132`) never calls `EvaluateAsync`.

The two skipped checks are not one sibling policy.

- Passkey sign-in calls `SignInProblemAsync` after the assertion (`complete-passkey-authentication-handler-application.cs:144-147`). The policy Design names that handler only (`passkey-audience-policy-application.cs:14-16`). Task 561 defines that sign-in as the path that never touches Microsoft 365, and requires the administrators-only 403 on that path. This route cannot start without the parked Entra ticket.
- Create completion re-evaluates `BootstrapCreate` (`entra-ticket-processor-application.cs:176-183`): tenant acceptance and `EntraAllowBootstrap`. `LinkAsync` evaluates `Link` (`entra-account-linker-application.cs:59-66`): tenant acceptance only, and only when the caller is already signed in. `EntraSignInEnabled` is read only for `Challenge` (`site-settings-entra-sign-in-policy-application.cs:40-47`). The mode Design says a disabled sign-in refuses new challenges and leaves in-flight tickets (`entra-sign-in-mode-application.cs:6-7`). Turning sign-in off during the park changes create, link, and already-have alike. Calling `EvaluateAsync(Link)` from `AttachToPrincipalAsync` would not refuse it either.
- `EntraAllowBootstrap` gates Create only (`entra-sign-in-mode-application.cs:10-12`). Already-have skipping that flag matches that sentence.
- "Link semantics without the merge" (`entra-account-linker-application.cs:19-20`) means an existing handle is a 409. It is not a call to the Link policy.

What stays open. No Design region and neither task 230 nor task 561 says whether the session at line 126 counts as the passkey sign-in task 561 limits to administrators. Record that on `PasskeyAudiencePolicy`. Add `SignInProblemAsync` only if the answer is yes: under `AdministratorsOnly` this route is how the non-administrator, whom task 561 sends to Microsoft 365, joins the passkey account task 230 kept. Separately, no source says whether attach must re-read `AcceptsEntraTenant`. A tenant removed during the park is refused by create and by link, and this path still stores the credential and issues one session. The next sync-hit checks the tenant (`entra-ticket-processor-application.cs:116-123`). Record that answer. A `Link` evaluation is one possible answer, not the repair for a gap.

Impact. Limited to those two open questions. The sign-in switch has no differential effect. A test that only turns `EntraSignInEnabled` off stays green on every completion route.

ORACLE_RESULT: Done

Status: complete
