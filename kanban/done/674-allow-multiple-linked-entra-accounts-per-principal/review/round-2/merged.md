# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b36cdd5d8e8545fbb05f7f35979c803bad78a93f..a9de977e63acd7a44d43823f21f39044b19a94e2
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 3 | 4 | 0 |
| nit | 2 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:89

Violation, fixed. The merge confirmation was unstyled HTML served at the OIDC callback URL, and a refresh failed. The callback now parks the proof and redirects to /Settings?link=merge. Settings renders a normal card with the username, the organization name and the kept account fingerprint. GetEntraMerge only peeks at the proof and checks that the session is the original caller. Tests load both the preview and the page twice before confirming.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/confirm-entra-merge-endpoint-server.cs:37

Violation, fixed for every listed trigger. Locked owner, already linked, expired or reused confirmation, and changed owner now redirect to Settings with a typed reason and a next step. Expiry and changed owner have their own problems. Tests cover the locked, already-linked and expired redirects and their text. The remaining missing-session case is recorded separately as M11.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/evidence/readme.md:1

Fixed. settings-merge.png and settings-locked.png were added, each with one readme line and a covers clause. The readme and Results state that the merge preview data in the screenshot is synthetic.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs:203

Fixed. Tests now cover a proof posted from another principal's session, an expired proof, a tenant removed and sign-in switched off between proof and confirmation, a locked owner, and a merge proof placed in the bootstrap choice cookie for both create and existing. Organization display name, domain and home fallback are checked, as is the organization in the Unlink text.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/get-credentials/get-credentials-contracts.cs:159

Fixed. DisplayName for an un-renamed Entra credential is the account hint, falling back to the provider label plus fingerprint. Matches also searches the organization label. Tests cover distinct names, the fallback and organization search.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-organization-application.cs:9

Fixed. The row title is the account hint and the context line is the organization name or domain. The tenant GUID shows only when neither is known and the tenant is not the home organization. settings-page.png confirms the result.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-account-linker-application.cs:187

Fixed. An inactive caller now gets AccountMerged, Quarantined or AccountNotMergeable instead of the passkey message. A processor test covers the locked and merged callers.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/identity/identity-problems-application.cs:24

Opportunity. The shared problem factories now carry a type that belongs to the Microsoft 365 link flow. Trigger (produced): a locked account signs in with a passkey or an agent key, and the 403 body has type urn:identity:link:locked. Rename, revoke or add passkey without a session returns urn:identity:link:sessionchanged. Adding a passkey that is already on the account returns urn:identity:link:alreadylinked. Before this change these bodies had no type. Impact: the problem type is a public contract field that clients branch on, as the SPA already does for the assistant-off type. It now gives a wrong meaning on endpoints that have nothing to do with linking, and it breaks the repo's own urn:timewarp:problem:* naming. RedirectLinkFailure also recovers the reason by splitting that string. Fix: give the general problems neutral types, for example urn:timewarp:problem:account-locked, or leave them untyped. Keep the mapping from problem to EntraLinkResult reason in the link layer (EntraTicketHttp) as an explicit switch. Recurrence: a test that a locked passkey sign-in does not return a link type.

### M9 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/identity/entra-sign-in-mode-application.cs:6

Opportunity, stale intent. SiteSettingsEntraSignInPolicy now refuses every mode when Microsoft 365 sign-in is off, so sign-ins already in progress and pending merges are refused too. That is a sound change, and the policy's own Design region explains it. The EntraSignInMode Design region still says Challenge is the only mode that returns Sign-in disabled and that in-flight tickets stay. Also stale: the Design region of challenge-entra-endpoint-server.cs lines 9-11 (404 and 403 for all modes, while link now redirects to Settings), the Design region of credentials-state.link-microsoft-365.cs line 14 (404 and 403 fallback), and the 'refuses new challenges' sentence in wwwroot/auth.md:192 and timewarp-identity/overview.md:62. Trigger (produced): the next agent reads the mode's Design region as intent and restores the old behavior. Fix: update those five places to say that sign-ins in progress and pending confirmations are also refused, that existing credentials and sessions stay, and that link refusals return to Settings. Recurrence: add a policy test that SyncHit, Link and BootstrapCreate return Sign-in disabled when the switch is off. entra-sign-in-policy-tests.cs covers only Challenge in that state.

### M10 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/pages/SettingsPage.razor:137

Violation, minor. Settings can say 'Microsoft 365 account not linked. This confirmation expired.' after a merge that succeeded. Triggers (produced, read from the code and not reproduced): a double-click on 'Merge into my current account' sends a second POST with a spent proof, and the browser shows that second answer. Pressing Back after a successful merge opens /Settings?link=merge again, where the proof is gone. Impact: the page contradicts the credential list below it at the most consequential step. Fix: disable the submit button after the first submit. For a spent or expired proof, use a neutral title and text, such as 'This confirmation is no longer available. If the account is not listed below, click Link Microsoft 365 again.' Recurrence: assert that text in the existing replay and expired tests.

### M11 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-endpoint-server.cs:153

Opportunity. One link refusal still leaves the browser on a bare page. Trigger (produced): the Settings tab is open, the session expires or the person signs out in another tab, and they click Link Microsoft 365. The button does a full-page navigation and the endpoint answers an empty 401. The Design region states this 401 on purpose, but the callback and the confirm POST now treat the same missing session as 'sessionchanged' and return to Settings with guidance. Impact: the same condition gives a clear message on two of the three link steps and a dead end on the first. Fix: call EntraTicketHttp.RedirectLinkFailure for the missing session in link mode, then update the Design region, the 401 response text and the test that expects Unauthorized. Settings requires sign-in, so the person reaches Login. Recurrence: the updated link-without-session test asserts the redirect.

### M12 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:87

Opportunity, missing record. The task asks for the generated app smoke, and Results records './bin/dev template-smoke' only before fix pass 2. That pass added a contract, a handler, a state action and changed Settings markup, all of which ship in generated apps. Impact: nothing recorded shows that the generated app still builds with the new files, although the pull request CI runs the same smoke. Fix: run './bin/dev template-smoke' once after this fix pass and record the result under Fix pass 3.

## Evidence

- settings-page.png
- settings-merge.png
- settings-locked.png

## Reviewer summary

Round 2 reviewed a9de977e6 (the fix is in b0f73488b) against the round 1 findings, the task and the launch note. All seven round 1 findings, M1 to M7, are fixed. No bugs are open. Three suggestions and two nits are new, so I am asking for one small fix pass.

What works now:
- Linking an account that belongs to someone else returns to Settings. A normal page card there names the proved account, its organization and the account being kept. Refreshing the page does not spend the proof.
- Refusals return to Settings with a sentence saying what to do.
- Tests cover a different signed-in person, an expired proof, a removed organization, sign-in switched off, a locked owner, and a merge proof misused in the first sign-in choice.
- The three screenshots look right as product pages. The two linked accounts are easy to tell apart.

What is open:
- M8: general identity problems, such as a locked account at passkey sign-in, now carry a problem type that names the Microsoft 365 link flow.
- M9: several Design notes and two guides still say that switching Microsoft 365 off affects only new challenges. It now also stops sign-ins already in progress.
- M10: a double-click on Merge, or Back after a merge, says "Microsoft 365 account not linked" although the merge succeeded.
- M11: clicking Link after the session has ended still gives a bare 401 page.
- M12: the generated-app smoke was recorded before this fix pass, not after it.

I ran no build, tests or audit. I read the recorded results in work.md. They cover the build, the affected test files and the audit for this fix pass. M10 and M11 come from reading the code. I did not reproduce them in a browser.

For the hand test: no handler covers the person cancelling on Microsoft's own page. That gap was there before this task, so it is not a finding here, but it may show an unfriendly page.

I added a round 2 line under Results in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M8, M9, M10, M11, M12
