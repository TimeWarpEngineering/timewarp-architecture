# Review round 5 — merged

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 021a558e3d345988ac8a80312f982eef695b39cd..ed7218bb3576bfb3b2c490506e63630c1755c873
- Round: 5
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 7 | 0 |
| nit | 0 | 3 | 2 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:89

Violation, fixed in round 2. The merge confirmation was unstyled HTML at the OIDC callback URL, and a refresh failed. The callback now parks the proof and redirects to a reloadable card in Settings. The merge of master did not change this file.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/confirm-entra-merge-endpoint-server.cs:37

Violation, fixed in round 2. Confirmation refusals redirect to Settings with a reason and a next step. The merge of master did not change this file, and its route is still listed in the OpenAPI exclusions.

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

Fixed in rounds 3 and 4. A link challenge without a session redirects to Settings, the endpoint no longer documents 401, and the last test that expected the 401 is corrected.

### M12 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:87

Fixed in round 3. The template smoke is recorded on the final product changes, and it was repeated and recorded again after the merge of master.

### M13 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-contracts.cs:6

Opportunity, stale comment left by the M11 fix. Trigger (produced): the Design region still says the challenge answers with a redirect 'or 401/403/404', but the endpoint no longer returns 401. Impact: a reader of the contracts file sees one status that no longer occurs. Fix: change it to 400/403/404 with the next edit to that file. Recurrence: the OpenAPI test asserts that 401 is absent. Wontfix rationale, unchanged from round 3: the endpoint's own Design region, its OpenAPI metadata and the tests are correct, and the comment's point (why there is no [ApiRoute]) still holds, so another fix pass is not worth it.

### M14 — Severity: nit — Status: wontfix

- Axis: general
- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:155

Violation, thin gate record. Trigger (produced): the 2026-12-30 integration section says all 16 test selections passed but lists 15 files. open-api-served-route-coverage-tests.cs, the test that guards the resolved web-server-open-api-excluded-routes.cs, is not among them. Impact: the record does not show that the resolved route list was tested after the merge. Fix: list the missing selection, or run that file and record it. Recurrence: build the recorded list from the test command's own summary. Wontfix rationale: the resolved list was checked by reading and equals master's list plus the one confirmation route, whose path is the same constant the endpoint maps. PR 928's CI should run that test in its integration suite before merge, so a fix pass would only add a line to the record.

## Evidence

- settings-page.png

## Reviewer summary

Round 5 reviewed ed7218bb3, which merges master into the task branch after task 719. The merge is correct, and no finding is open.

**Merge resolution**
- `web-server-open-api-excluded-routes.cs` was the only product file in conflict. It now equals master's list plus this task's one line for the merge confirmation route, as the resume note asked.
- `source/Directory.Build.props` matches master at 2.0.0-beta.51. The latest release tag is beta.50.
- The merge changed one more product file, `directory-sync-tests.cs`. Those edits only shorten formatting to stay under the 500-line limit; no assertion was dropped.

**Effect of task 719**
- Directory sync still looks people up only by the home organization's tenant ID plus object ID. An account from another organization cannot match, even with the same object ID.
- The test for a person with two linked accounts survived the merge. It covers match, update and lock.
- This task's identity server code writes no HTML, so it does not trip the new TWA0059 rule. No references to the removed `DirectoryPage` remain.

**Findings**
- M1 to M12 stay fixed, and M13 stays accepted as wontfix.
- M14 is a new nit, also wontfix. `work.md` says 16 test selections passed but lists 15. The route coverage test that guards the resolved list is not among them.
- The disposition stays accepted-exceptions.

**Gates**
- I ran no build, tests or audit. `work.md` records a clean build, passing targeted tests, a passing template smoke, and an audit with 0 failures and 4 warnings.

**Before merge**
- CI on PR 928 was still running for fd7a68dc8 when I last checked: fast, integration, publish and template-smoke. The integration job should run the test behind M14, so wait for it to go green. The reviewed commit adds only one `work.md` line on top of fd7a68dc8.
- Signing in through the real Microsoft account picker with two real organizations is still a manual check. The steps are in Results.

I added round 5 to `work.md` and `review/disposition.md`, both left unstaged for the host.
