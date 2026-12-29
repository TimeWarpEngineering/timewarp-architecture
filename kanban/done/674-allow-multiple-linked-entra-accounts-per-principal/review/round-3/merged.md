# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a9de977e63acd7a44d43823f21f39044b19a94e2..be9b55ed4916a603ed49c5d89a9938aad1c58211
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 7 | 0 |
| nit | 0 | 3 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:89

Violation, fixed in round 2. The merge confirmation was unstyled HTML at the OIDC callback URL, and a refresh failed. The callback now parks the proof and redirects to /Settings?link=merge, where a reloadable card names the account, the organization and the account being kept. This round's delta does not change that.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/confirm-entra-merge-endpoint-server.cs:37

Violation, fixed in round 2. Locked owner, already linked, expired or reused confirmation and changed owner redirect to Settings with a reason and a next step. The explicit switch added in this round keeps every one of those reasons.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/evidence/readme.md:1

Fixed in round 2. The merge and locked states have screenshots with readme lines and covers clauses. This pass added settings-unavailable.png with its own line.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs:203

Fixed in round 2. Tests cover another principal's session, an expired proof, a removed tenant, sign-in switched off, a locked owner and a merge proof misused in the bootstrap choice.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/get-credentials/get-credentials-contracts.cs:159

Fixed in round 2. An Entra credential without a nickname shows its account hint, or the provider label plus fingerprint. Search also matches the organization.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-organization-application.cs:9

Fixed in round 2. Each row shows the account as its title and the organization name or domain below it. settings-page.png confirms it.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-account-linker-application.cs:187

Fixed in round 2. An inactive caller gets a merged, locked or not-mergeable refusal instead of the passkey message.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/identity-problems-application.cs:22

Fixed. The shared factories use neutral urn:timewarp:problem:* constants. EntraLinkResult.ProblemType and the string split are gone, and no urn:identity:link value remains in the tree. EntraTicketHttp.RedirectLinkFailure maps each type to a Settings reason in an explicit switch with a generic fallback. The locked passkey sign-in test asserts the account-locked type.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-sign-in-mode-application.cs:6

Fixed. All five named places (the three Design regions, auth.md and overview.md) say that turning Microsoft 365 off also stops sign-ins in progress and pending merges, that existing credentials and sessions stay, and that link refusals return to Settings. The policy test covers every EntraSignInMode value with the switch off.

### M10 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/pages/SettingsPage.razor:121

Fixed. A native submit handler disables Merge on the first submit, and Results records a browser check of one real POST. A spent or expired proof shows the title 'Microsoft 365 confirmation' and text that sends the person to the account list first. The replay and expired tests assert that text.

### M11 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-endpoint-server.cs:149

Fixed. A link challenge without a session redirects to Settings with the sessionchanged guidance. The endpoint's Design region and OpenAPI metadata no longer list 401, and the link-without-session and OpenAPI tests assert the redirect.

### M12 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:87

Fixed. Fix pass 3 records './bin/dev template-smoke' passing on the final changes, with 701 web, 14 API and 19 shared tests passing in the generated app.

### M13 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-contracts.cs:6

Opportunity, stale comment left by the M11 fix. Trigger (produced): the Design region still says the challenge answers with a redirect 'or 401/403/404', but the endpoint no longer returns 401. Impact: a reader of the contracts file sees one status that no longer occurs. Fix: change it to 400/403/404 with the next edit to that file. Recurrence: the OpenAPI test already asserts that 401 is absent. Wontfix rationale: the endpoint's own Design region, its OpenAPI metadata and the tests are correct, and the comment's point (why there is no [ApiRoute]) still holds, so another fix pass is not worth it.

## Evidence

- settings-page.png
- settings-merge.png
- settings-locked.png
- settings-unavailable.png

## Reviewer summary

Round 3 reviewed be9b55ed4 (the fix is in 1579a644f) against the round 2 findings. M8 to M12 are fixed, so M1 to M12 are all closed and no finding is open.

What changed since round 2:
- Identity problems now have neutral types, such as account-locked. The Microsoft 365 link code maps each one to its own message in Settings.
- The design notes and both guides now say that turning Microsoft 365 off also stops sign-ins in progress and pending merges.
- Merge is disabled after the first click. A used or expired confirmation now shows neutral text that tells the person to check the account list.
- Clicking Link after the session has ended returns to Settings instead of a bare 401 page.
- The generated-app smoke was repeated after this fix pass and passed.

I found one new nit, M13: a design comment still lists 401 among the challenge statuses. I marked it wontfix because it does not affect behavior, the API document or the tests. The disposition is accepted-exceptions.

I opened all four screenshots. The two linked accounts are easy to tell apart, and the merge, locked and expired messages are clear and well placed.

I ran no build, tests or audit. The record in work.md covers them for this fix pass: a clean build, 46 passing tests, the template smoke, and an audit with 0 failures and 4 warnings.

Remaining checks and risks:
- The real Microsoft account picker, with two real organizations, is still a manual check. The steps are in Results.
- No handler covers cancelling on Microsoft's own page. That gap was there before this task.
- The branch was 8 commits behind master when I checked, without a fetch.

I added the round 3 result to work.md and wrote review/disposition.md. Both are unstaged for the host.
