# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a9de977e63acd7a44d43823f21f39044b19a94e2..be9b55ed4916a603ed49c5d89a9938aad1c58211
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:89

Violation, fixed in round 2. The merge confirmation was unstyled HTML at the OIDC callback URL, and a refresh failed. The callback now parks the proof and redirects to /Settings?link=merge, where a reloadable card names the account, the organization and the account being kept. This round's delta does not change that.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/identity/challenge-entra/confirm-entra-merge-endpoint-server.cs:37

Violation, fixed in round 2. Locked owner, already linked, expired or reused confirmation and changed owner redirect to Settings with a reason and a next step. The explicit switch added in this round keeps every one of those reasons.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/evidence/readme.md:1

Fixed in round 2. The merge and locked states have screenshots with readme lines and covers clauses. This pass added settings-unavailable.png with its own line.

### M4 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs:203

Fixed in round 2. Tests cover another principal's session, an expired proof, a removed tenant, sign-in switched off, a locked owner and a merge proof misused in the bootstrap choice.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/get-credentials/get-credentials-contracts.cs:159

Fixed in round 2. An Entra credential without a nickname shows its account hint, or the provider label plus fingerprint. Search also matches the organization.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/entra-organization-application.cs:9

Fixed in round 2. Each row shows the account as its title and the organization name or domain below it. settings-page.png confirms it.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/identity/entra-account-linker-application.cs:187

Fixed in round 2. An inactive caller gets a merged, locked or not-mergeable refusal instead of the passkey message.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/identity-problems-application.cs:22

Fixed. The shared factories use neutral urn:timewarp:problem:* constants. EntraLinkResult.ProblemType and the string split are gone, and no urn:identity:link value remains in the tree. EntraTicketHttp.RedirectLinkFailure maps each type to a Settings reason in an explicit switch with a generic fallback. The locked passkey sign-in test asserts the account-locked type.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/entra-sign-in-mode-application.cs:6

Fixed. All five named places (the three Design regions, auth.md and overview.md) say that turning Microsoft 365 off also stops sign-ins in progress and pending merges, that existing credentials and sessions stay, and that link refusals return to Settings. The policy test covers every EntraSignInMode value with the switch off.

### M10 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/pages/SettingsPage.razor:121

Fixed. A native submit handler disables Merge on the first submit, and Results records a browser check of one real POST. A spent or expired proof shows the title 'Microsoft 365 confirmation' and text that sends the person to the account list first. The replay and expired tests assert that text.

### M11 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-endpoint-server.cs:149

Fixed. A link challenge without a session redirects to Settings with the sessionchanged guidance. The endpoint's Design region and OpenAPI metadata no longer list 401, and the link-without-session and OpenAPI tests assert the redirect.

### M12 — Severity: nit — Status: fixed

- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:87

Fixed. Fix pass 3 records './bin/dev template-smoke' passing on the final changes, with 701 web, 14 API and 19 shared tests passing in the generated app.

### M13 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-contracts.cs:6

Opportunity, stale comment left by the M11 fix. Trigger (produced): the Design region still says the challenge answers with a redirect 'or 401/403/404', but the endpoint no longer returns 401. Impact: a reader of the contracts file sees one status that no longer occurs. Fix: change it to 400/403/404 with the next edit to that file. Recurrence: the OpenAPI test already asserts that 401 is absent. Wontfix rationale: the endpoint's own Design region, its OpenAPI metadata and the tests are correct, and the comment's point (why there is no [ApiRoute]) still holds, so another fix pass is not worth it.

## Reviewer notes

Reviewed the delta a9de977e6..be9b55ed4: 13 product and test files, plus the updated Results and evidence. I traced each problem type from its factory to the link redirect switch and the Settings message, and found no reason lost and no leftover link-specific type. I checked the missing-session path through the challenge, callback and confirmation endpoints, and all three now give the same guidance. I read the Settings markup for the submit guard and the neutral expiry message, and compared the Design regions, both guides, the OpenAPI metadata and the tests with the code. The goal restatement still matches the task, so there is no misread to record. No assertion was weakened: the changed expectations match the intended redirect and the new text. The recorded gates cover this pass. M8 to M12 are fixed. One stale status in a comment (M13) is accepted as wontfix. As a product page, Settings has a fitting title, the messages sit above the credentials they refer to, and the two accounts are clearly distinguished by username and organization.
