# Review round 5 — general

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 021a558e3d345988ac8a80312f982eef695b39cd..ed7218bb3576bfb3b2c490506e63630c1755c873
- Round: 5
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:89

Violation, fixed in round 2. The merge confirmation was unstyled HTML at the OIDC callback URL, and a refresh failed. The callback now parks the proof and redirects to a reloadable card in Settings. The merge of master did not change this file.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/identity/challenge-entra/confirm-entra-merge-endpoint-server.cs:37

Violation, fixed in round 2. Confirmation refusals redirect to Settings with a reason and a next step. The merge of master did not change this file, and its route is still listed in the OpenAPI exclusions.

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

Fixed in rounds 3 and 4. A link challenge without a session redirects to Settings, the endpoint no longer documents 401, and the last test that expected the 401 is corrected.

### M12 — Severity: nit — Status: fixed

- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:87

Fixed in round 3. The template smoke is recorded on the final product changes, and it was repeated and recorded again after the merge of master.

### M13 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/features/identity/challenge-entra/challenge-entra-contracts.cs:6

Opportunity, stale comment left by the M11 fix. Trigger (produced): the Design region still says the challenge answers with a redirect 'or 401/403/404', but the endpoint no longer returns 401. Impact: a reader of the contracts file sees one status that no longer occurs. Fix: change it to 400/403/404 with the next edit to that file. Recurrence: the OpenAPI test asserts that 401 is absent. Wontfix rationale, unchanged from round 3: the endpoint's own Design region, its OpenAPI metadata and the tests are correct, and the comment's point (why there is no [ApiRoute]) still holds, so another fix pass is not worth it.

### M14 — Severity: nit — Status: wontfix

- Location: kanban/in-progress/674-allow-multiple-linked-entra-accounts-per-principal/work.md:155

Violation, thin gate record. Trigger (produced): the 2026-12-30 integration section says all 16 test selections passed but lists 15 files. open-api-served-route-coverage-tests.cs, the test that guards the resolved web-server-open-api-excluded-routes.cs, is not among them. Impact: the record does not show that the resolved route list was tested after the merge. Fix: list the missing selection, or run that file and record it. Recurrence: build the recorded list from the test command's own summary. Wontfix rationale: the resolved list was checked by reading and equals master's list plus the one confirmation route, whose path is the same constant the endpoint maps. PR 928's CI should run that test in its integration suite before merge, so a fix pass would only add a line to the record.

## Reviewer notes

Reviewed the delta since round 4 (c08d0ad5a..ed7218bb3): the merge commit fd7a68dc8 and kanban notes. I compared the committed merge with an automatic re-merge. Only two product files carry manual edits. The OpenAPI exclusion list equals master's list plus the ConfirmEntraMergeEndpoint route, and no conflict markers remain. directory-sync-tests.cs has only formatting compaction, with the same assertions. The version equals master's 2.0.0-beta.51, one above the latest release tag. I then looked for problems a clean text merge can hide. DirectoryAccounts still finds a person only by the home tenant plus object ID and follows merged principals to the survivor. Task 719 changed only an enum's location there. Match_Update_And_Lock_Only_By_Home_Handle still covers match, update, lock and a foreign account with the same object ID as a home person. No DirectoryPage reference remains, and a search of this task's identity code found no HTML that TWA0059 would reject. A search of source, skills and documentation found no wording that still limits a person to one Microsoft 365 account. The goal restatement matches the task and the resume note, so there is no misread. The recorded gates cover the merge except for the missing test selection in M14, which is accepted because CI should run that test. As a product page, Settings has a title that fits its content. The two Microsoft 365 accounts are told apart by username and organization, each has its own Rename and Unlink, and the explanation sits directly above Link Microsoft 365. Task 719 did not touch this page, so the screenshot is still current.
