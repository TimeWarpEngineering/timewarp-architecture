# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 6a49b39d74baae08872b708ca78f1298377f4731..c08d0ad5acd6a082cf851472baa9b1441e63665c
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:89

Violation, fixed in round 2. The merge confirmation was unstyled HTML at the OIDC callback URL, and a refresh failed. The callback now parks the proof and redirects to a reloadable card in Settings. Not touched by this round's delta.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/identity/challenge-entra/confirm-entra-merge-endpoint-server.cs:37

Violation, fixed in round 2. Confirmation refusals redirect to Settings with a reason and a next step. Not touched by this round's delta.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/evidence/readme.md:1

Fixed in round 2. The merge and locked states have screenshots with readme lines and covers clauses.

### M4 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs:203

Fixed in round 2. Tests cover another principal's session, an expired proof, a removed tenant, sign-in switched off, a locked owner and a merge proof misused in the bootstrap choice.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/get-credentials/get-credentials-contracts.cs:159

Fixed in round 2. An Entra credential without a nickname shows its account hint, or the provider label plus fingerprint. Search also matches the organization.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/entra-organization-application.cs:9

Fixed in round 2. Each row shows the account as its title and the organization below it. settings-page.png, opened again this round, confirms it.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/identity/entra-account-linker-application.cs:187

Fixed in round 2. An inactive caller gets a merged, locked or not-mergeable refusal instead of the passkey message.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/identity-problems-application.cs:22

Fixed in round 3. The shared factories use neutral problem types, and the link handler maps each type to a Settings reason in an explicit switch with a generic fallback.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/entra-sign-in-mode-application.cs:6

Fixed in round 3. The Design regions and both guides say that turning Microsoft 365 off also stops sign-ins in progress and pending merges.

### M10 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/pages/SettingsPage.razor:121

Fixed in round 3. Merge is disabled on the first submit, and a spent or expired proof shows neutral guidance to check the account list first.

### M11 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-endpoint-server.cs:149

Fixed. A link challenge without a session redirects to Settings, and the endpoint no longer documents 401. This round removes the last test that still expected the 401 (open-api-operation-security-tests.cs), which had failed CI run 52572788162.

### M12 — Severity: nit — Status: fixed

- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:87

Fixed in round 3. Fix pass 3 records a passing template smoke on the final product changes. Fix pass 4 changes only a test file and records its own targeted tests.

### M13 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-contracts.cs:6

Opportunity, stale comment left by the M11 fix. Trigger (produced): the Design region still says the challenge answers with a redirect 'or 401/403/404', but the endpoint no longer returns 401. Impact: a reader of the contracts file sees one status that no longer occurs. Fix: change it to 400/403/404 with the next edit to that file. Recurrence: the OpenAPI test asserts that 401 is absent. Wontfix rationale, unchanged from round 3: the endpoint's own Design region, its OpenAPI metadata and the tests are correct, and the comment's point (why there is no [ApiRoute]) still holds, so another fix pass is not worth it.

## Reviewer notes

Reviewed the delta be9b55ed4..c08d0ad5a. Outside the kanban folder it changes one file, open-api-operation-security-tests.cs. I checked first whether the edit weakens a test to get CI green. It does not. The 401 left the endpoint on purpose in fix pass 3 (M11), and work.md gives the reason. The allowlist is deleted, so the credential rule now covers every operation that documents 401. The renamed test still asserts empty security on the challenge, and open-api-anonymous-intent-tests.cs asserts that 401 is absent. I read the endpoint code and its metadata, and neither returns nor documents 401. The CI log shows this was the only failing test, 1 of 810. A search of source, tests, skills and documentation found no other stale 401 claim for this endpoint except the accepted M13 comment. The recorded build, targeted tests and audit cover the change. The goal restatement still matches the task, so there is no misread to record. As a product page, Settings has a title that fits its content, the two Microsoft 365 accounts are clearly told apart by username and organization, each has its own Unlink, and the explanation sits directly above Link Microsoft 365.
