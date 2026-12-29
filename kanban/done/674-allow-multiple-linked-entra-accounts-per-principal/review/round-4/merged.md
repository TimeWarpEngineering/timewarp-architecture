# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 6a49b39d74baae08872b708ca78f1298377f4731..c08d0ad5acd6a082cf851472baa9b1441e63665c
- Round: 4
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

Violation, fixed in round 2. The merge confirmation was unstyled HTML at the OIDC callback URL, and a refresh failed. The callback now parks the proof and redirects to a reloadable card in Settings. Not touched by this round's delta.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/confirm-entra-merge-endpoint-server.cs:37

Violation, fixed in round 2. Confirmation refusals redirect to Settings with a reason and a next step. Not touched by this round's delta.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/evidence/readme.md:1

Fixed in round 2. The merge and locked states have screenshots with readme lines and covers clauses.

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

Fixed in round 2. Each row shows the account as its title and the organization below it. settings-page.png, opened again this round, confirms it.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-account-linker-application.cs:187

Fixed in round 2. An inactive caller gets a merged, locked or not-mergeable refusal instead of the passkey message.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/identity-problems-application.cs:22

Fixed in round 3. The shared factories use neutral problem types, and the link handler maps each type to a Settings reason in an explicit switch with a generic fallback.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-sign-in-mode-application.cs:6

Fixed in round 3. The Design regions and both guides say that turning Microsoft 365 off also stops sign-ins in progress and pending merges.

### M10 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/pages/SettingsPage.razor:121

Fixed in round 3. Merge is disabled on the first submit, and a spent or expired proof shows neutral guidance to check the account list first.

### M11 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-endpoint-server.cs:149

Fixed. A link challenge without a session redirects to Settings, and the endpoint no longer documents 401. This round removes the last test that still expected the 401 (open-api-operation-security-tests.cs), which had failed CI run 52572788162.

### M12 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:87

Fixed in round 3. Fix pass 3 records a passing template smoke on the final product changes. Fix pass 4 changes only a test file and records its own targeted tests.

### M13 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-contracts.cs:6

Opportunity, stale comment left by the M11 fix. Trigger (produced): the Design region still says the challenge answers with a redirect 'or 401/403/404', but the endpoint no longer returns 401. Impact: a reader of the contracts file sees one status that no longer occurs. Fix: change it to 400/403/404 with the next edit to that file. Recurrence: the OpenAPI test asserts that 401 is absent. Wontfix rationale, unchanged from round 3: the endpoint's own Design region, its OpenAPI metadata and the tests are correct, and the comment's point (why there is no [ApiRoute]) still holds, so another fix pass is not worth it.

## Evidence

- settings-page.png

## Reviewer summary

Round 4 reviewed c08d0ad5a, the fix for the red CI run. The fix is correct, and no finding is open.

**What failed.** In CI run 52572788162, 1 of 810 web-server tests failed: `Allowlisted_Entra_Challenge_Should_Stay_Anonymous`. It still expected the Microsoft 365 challenge endpoint to document a 401. Fix pass 3 had deliberately replaced that 401 with a redirect to Settings. My round 3 review missed this leftover test.

**What changed.** Only one test file changed outside the kanban folder. The special exception for that endpoint is gone, so the rule "an operation that documents 401 must require a credential" now covers every operation. This tightens the check: if the 401 came back on this anonymous endpoint, two tests would fail.

**Findings.** There are no new findings. M1 to M12 stay fixed. M13, a stale 401 in one design comment, stays accepted as wontfix. The disposition is still accepted-exceptions.

**Gates.** I ran no build, tests or audit. `work.md` records a clean build, 7/7 and 6/6 passing in the two OpenAPI test files, and an audit with 0 failures and 4 warnings.

**Remaining checks and risks**
- When I checked, PR 928 had no CI checks for the fixed commit. The full suite still has to go green there before merge.
- The real Microsoft account picker, with two real organizations, is still a manual check. The steps are in Results.
- The branch is 11 commits behind master. A trial merge against the local `origin/master`, without a fetch, showed no conflicts.

I added round 4 to `work.md` and `review/disposition.md`. Both are unstaged for the host.
