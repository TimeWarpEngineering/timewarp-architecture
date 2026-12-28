# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 97d4e4df005d72db4a8e52317578007165113238..d8ea7ecbd415f753f1f867a0e70c1dcee2b8ddeb
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 5 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/account-lock-circuit-handler-tests.cs:17

Opportunity. The guard that ends an already open Interactive Server page had no automated test. Fixed in round 2: a test covers host registration, an anonymous circuit, and the active, locked and unlocked states, including the forced navigation to /Login. This round's delta does not touch it.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs:45

Opportunity. The lock endpoint had no HTTP test and its delegated-caller branches were untested. Fixed in round 2: HTTP tests cover 401, 403, 400, 409 and 200 with the actor in history, and delegated-rights-guard-tests.cs covers an agent acting for a person. This round's delta does not touch them.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/principals/account-lock-entry-domain.cs:7

Opportunity. The history stored who acted as a formatted English string. Fixed in round 2: the entry, the contract and the regenerated migration use typed actor, subject and sync name fields, and the page links to the accounts. The links are unchanged in the new Lock history card.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:376

Violation of the rendered-dates rule, plus list presentation. Fixed in round 2: times use UtcDateTime with the Z form and the list is an unnumbered ul. The title now comes from the Lock history card.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/identity-problems-application.cs:96

Violation. Two words were used for one state and the choice was not recorded in the product. Fixed in round 2: the refusal says 'This account is locked. Contact an administrator.', a Design region states the IsQuarantined mapping, and glossary.md has a 'locked account' row.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/principals/set-account-lock/set-account-lock-contracts.cs:27

Opportunity. The desired-state command was not marked safe to retry. Fixed in round 2: Command implements IIdempotentCommand and the Design region gives the reason.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:376

Violation. The unstyled h3 'Lock history' was larger than its card title and touched the confirmation buttons. Fixed: the list is in its own Section titled 'Lock history', rendered only when LockHistory has entries. The new screenshot shows the same title style as the other cards and clear separation from the confirmation.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:354

Violation. The 'Account access' card could render with a title and no content. Fixed: it renders only when SurvivingAccount is null, and it passes Policy AdminPrincipalsManage to Section, which wraps the whole card in an AuthorizeView. Confirmed by reading the page and Section.razor; these two states were not checked in a browser.

## Evidence

- principal-detail-page.png

## Reviewer summary

The last two findings, M7 and M8, are fixed. No finding is open, so the review is clean after three rounds.

I reviewed the changes since round 2, at d8ea7ecbd. The only product file changed is the principal detail page. The implementer's restatement still matches the task, so there is no misread to record.

**What is fixed:**
- **M7:** Lock history is now its own card with the standard title style, and it only appears when there is history. The new screenshot confirms it.
- **M8:** The Account access card is left out for merged accounts and hidden from viewers who cannot manage principals. I confirmed this by reading the page and the shared Section component. Neither the implementer nor I checked those two cases in a browser.

**Minor layout effect, not a finding:** when the Account access card is hidden from a read-only viewer, the shared Section component still leaves an empty wrapper. That adds one extra 16px gap between cards.

**Checks:** I ran no build, tests, audit or hooks. The record shows a clean build, two passing test files and a passing audit after this fix. Template smoke has not been run again since the first implementation pass, so the pull request's CI has to confirm it. The branch is three commits behind the local copy of master, all kanban commits by title, and a trial merge had no conflicts.

I added the review disposition to the Results in work.md and left it uncommitted for the host.
