# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6a49b39d74baae08872b708ca78f1298377f4731..b36cdd5d8e8545fbb05f7f35979c803bad78a93f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:89

Violation. The new 'Merge accounts?' page is a bare HTML string written as a 200 response at the OIDC callback URL (/signin-oidc?code=...&state=...). Trigger (produced): link an account that another principal owns, then refresh the page, or click Cancel and press Back. The page is no-store, so the browser calls the callback again. The code and the correlation cookie are already spent, and the entra scheme registers no OnRemoteFailure, so the OIDC handler throws and the person gets a server error (read from the code, not reproduced). Impact: this is the most consequential screen in the flow, and it is also the only one with no app shell, brand, styling or dark mode; its CSP default-src 'none' blocks any stylesheet. It names the organization only as a GUID, while Settings shows the organization name for the same tenant. It does not say which account is kept. The task asks to protect the caller against confusion about which Entra account they proved. Fix: do what the bootstrap choice in the same method does. Park the claims, redirect to a clean local URL, and render a normal Blazor page in the pattern of ChooseMicrosoft365Page, showing the username, the organization name and the fingerprint of the account being kept. Keep the single-use proof bound to caller and owner. Recurrence: a test that the link callback always answers with a redirect to a local page, and that the page can be loaded twice before confirmation.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/features/identity/challenge-entra/confirm-entra-merge-endpoint-server.cs:37

Violation. Refusals in the browser link and merge flow end on raw problem JSON with no way back. The launch note says linking an account owned by another principal must lead to the merge 'or to a message that says what to do. It must not be a dead end.' Triggers (produced): (1) the other principal is locked: the callback prints 409 'This Entra account is already registered to an account.'; (2) the person picks an account that is already linked: 409 JSON; (3) the confirmation is older than ten minutes, was submitted twice, or the server restarted: the POST prints EntraChoiceExpired, 'sign in with Microsoft 365 again'. That advice is wrong here, because signing in with that account opens the other principal instead of returning to the link; (4) ownership changed after the proof: AccountNotMergeable says only active human accounts can merge, which is not the reason. Impact: the person is stranded on a JSON document, in the exact scenario Steven will test by hand. Fix: for link mode and the confirm POST, redirect back to Settings (or the page from M1) with a typed reason, and show a message that names the next step, for example 'This confirmation expired. Click Link Microsoft 365 again.' or 'That account is locked. Contact an administrator.' Give the merge expiry and changed-owner cases their own problems. Recurrence: tests for the locked-owner, already-linked and expired cases that assert a redirect to a page with the message.

### M3 — Severity: suggestion — Status: open

- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/evidence/readme.md:1

Violation of the task's evidence rule, recorded as a suggestion because it is a missing record. The launch note and the restatement ask for one screenshot for each changed page or component. The change adds a new page, the merge confirmation, but evidence/ holds only settings-page.png, and Results does not mention the gap. Impact: nobody has recorded what the merge page looks like, and its layout problem (M1) went unnoticed. Fix: after M1 and M2, save a screenshot of the merge confirmation and one of a refusal message, each with one readme line and a covers clause.

### M4 — Severity: suggestion — Status: open

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs:96

Opportunity. Several safeguards the task asks to cover have no test. The confirm endpoint is tested only for the happy path and replay. Not tested: (a) a proof posted with a different signed-in principal's session is refused and moves nothing, which is the caller binding that makes the form safe; (b) the tenant is removed from the accepted list, or Microsoft 365 sign-in is switched off, between proof and confirmation; (c) an expired proof; (d) a merge proof placed in the bootstrap choice cookie is refused by choice/create and choice/existing (the new CallerPrincipalId: null checks). On labels, the only tenant assertion is the text 'Organization (', so the accepted tenant's DisplayName, its Domain and the 'Home organization' fallback in GetCredentials.Handler.TenantLabel are never checked, nor is the tenant in the Unlink confirmation. Impact: a regression in the binding or the labels would pass the suite. Fix: add these cases to the existing link, bootstrap and credential presenter test classes.

### M5 — Severity: suggestion — Status: open

- Location: source/container-apps/web/features/identity/get-credentials/get-credentials-contracts.cs:159

Opportunity. CredentialSummary.DisplayName is the label of the 'credential' @ type in Ask (LabelProperty). It falls back to the provider label, so every linked account that has not been renamed is called 'Microsoft 365'. Trigger (produced by this change): two linked accounts, then @credential in Ask. Impact: the choices have identical names, so the person can pick the wrong account. Before this change there was at most one active Microsoft 365 credential per principal. CredentialSummary.Matches also skips the new TenantLabel, so searching by organization finds nothing. Fix: for an Entra credential with no nickname, build DisplayName from the account hint, falling back to label plus fingerprint as passkeys do, and add TenantLabel to Matches. Update the property description and the Design region. Recurrence: a contract test that two un-renamed Entra summaries have different DisplayName values.

### M6 — Severity: suggestion — Status: open

- Location: source/container-apps/web/features/identity/get-credentials/get-credentials-handler-application.cs:71

Opportunity, from the Settings screenshot. The account and organization line does tell the two rows apart, but it always adds the full tenant GUID, for example 'alex@south.example.test · Southridge Design (20000000-0000-4000-8000-000000000002)'. The GUID takes about half of the line and also appears in the Unlink confirmation. It means nothing to the person reading it, and each row already has a short fingerprint as an exact discriminator. Both row titles are also the same, 'Microsoft 365', under a section with that same heading, while the part that identifies the account is in muted text. Fix: show the GUID only when no display name or domain is known, and use the account hint as the row title for an un-renamed Entra credential, with the organization on the context line.

### M7 — Severity: nit — Status: open

- Location: source/container-apps/web/features/identity/entra-account-linker-application.cs:190

Violation, minor. The new inactive-principal guard in AddEntraCredentialAsync returns IdentityProblems.AuthenticationFailed, whose text is 'The passkey could not be verified.' No passkey is involved in linking. Trigger (produced): the caller's principal is merged or locked in another session while the Microsoft round trip is finishing. Impact: a wrong message. For a merged caller the guard also runs before the AccountMerged answer in the catch block below, which used to give the right one. Fix: return AccountMerged when MergedIntoPrincipalId is set, Quarantined when the principal is locked, and AccountNotMergeable or a link-specific problem otherwise.

## Reviewer notes

I read the full source and test diff, the linker, the ticket processor and HTTP adapter, the parked claims store, the account merger, the session cookie setup, directory sync and its store, the Settings page and row presenter, the shipped guidance, and the recorded results.

Identity rules hold. Handles stay unique per tenant and object ID, and competing links are settled by the store's unique handle. Revoked handles are refused for sign-in, link and attach. Each sign-in stamps only the credential used. Policy and ownership are checked again at confirmation, and bootstrap endpoints refuse merge tickets. The switch to a query-mode callback is justified, because the Lax session cookie has to reach the callback, and the round-trip test covers it. The confirm route falls under the existing api/identity ingress prefix.

Directory sync matches on home tenant plus object ID, and the new test covers match, update, lock and a foreign account that reuses a home object ID. By reading, two home accounts on one principal are also safe: one row wins and the other is skipped, so one person leaving does not lock the shared principal.

The weak area is the browser experience around a foreign-owned account: the merge page (M1), the JSON refusals (M2) and the missing screenshot (M3). Test coverage of the merge binding and organization names is thin (M4). Identification of linked accounts can be better in Ask (M5) and in Settings (M6). M7 is a wrong message.

Screenshot settings-page.png: the title, breadcrumb and sections match the content. Two accounts with different organizations each have their own Rename and Unlink, and Link Microsoft 365 sits below them with a clear explanation. The accounts can be told apart, but the GUIDs and identical titles add noise.

The recorded gates cover the change. The goal restatement matches the task.
