# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b55e270d1423359da1d4e76593d0b3923605de13..97d4e4df005d72db4a8e52317578007165113238
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 2 | 3 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/account-lock-circuit-handler-tests.cs:17

Opportunity. The guard that ends an already open Interactive Server page had no automated test. Fixed: the new test checks that the host registers the handler and that an anonymous circuit passes through. It then keeps one handler, with the HttpContext cleared after construction, across active, locked and unlocked states. A locked account does not reach the next step and is sent to /Login with forceLoad.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs:45

Opportunity. The lock endpoint had no HTTP test and its delegated-caller branches were untested. Fixed: HTTP tests cover anonymous 401, Member 403, principals-read-only 403, missing isLocked 400, sole administrator 409, and 200 with the administrator recorded in history. delegated-rights-guard-tests.cs covers refusal on the agent itself and on its human with no history written, and success on another account with both ids recorded.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/principals/account-lock-entry-domain.cs:7

Opportunity. The history stored who acted as a formatted English string. Fixed: AccountLockEntry has ActorPrincipalId, SubjectPrincipalId and SyncName, a private constructor, and the FromPrincipal and FromSync factories. LockChangeDto returns the same fields and the page builds the sentence with account links. The unreleased migration was regenerated as 20261228042037_AddAccountLocks, and its operations, target model and snapshot agree.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:378

Violation of the rendered-dates rule, plus list presentation. Fixed: times use UtcDateTime with the Z form, the list is a ul, and it has a Lock history heading. How that new heading looks is a separate finding, M7.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/identity-problems-application.cs:96

Violation. Two words were used for one state and the choice was not recorded in the product. Fixed: the detail now says 'This account is locked. Contact an administrator.', the Design region of account-lock-service-application.cs states the IsQuarantined mapping, and glossary.md has a 'locked account' row.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/principals/set-account-lock/set-account-lock-contracts.cs:27

Opportunity. The desired-state command was not marked safe to retry. Fixed: Command implements IIdempotentCommand and the Design region gives the reason.

### M7 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:378

Violation, seen in principal-detail-page.png. The new <h3>Lock history</h3> has no class. app.css only resets heading margins to 0, so the h3 renders at a default size far larger than the 18px 'Account access' card title it sits under, and it touches the Confirm unlock and Cancel buttons. Trigger (produced): any account with lock history. Impact: the page hierarchy is inverted, so a subsection looks more important than its card, and the history still runs into the confirmation. Fix: replace the h3 with the shared component, <Section Title="Lock history">, holding the ul and rendered only when LockHistory has entries. That gives the standard title style and spacing with no new CSS. Retake the screenshot. Recurrence: the shared Section component owns title styling. No new check is needed for one site.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:352

Violation, missed in round 1. The 'Account access' Section is always rendered, but its content is conditional. The button needs an account that is not merged and a viewer with admin.principals.manage, and the list needs history. Trigger (produced): open a merged account that was never locked, or open any never-locked account with only admin.principals.read, which is all the page policy requires. Impact: the page shows a card with a title and nothing in it. Fix: with the history moved to its own Section (M7), render 'Account access' only when SurvivingAccount is null, and pass Policy="@PermissionIds.AdminPrincipalsManage" to that Section in place of the inner AuthorizeView. Recurrence: Section's Policy parameter hides the whole card. No new check is needed for one site.

## Evidence

- principal-detail-page.png

## Reviewer summary

All six round 1 findings are fixed. I found two new small layout problems on the admin page, so I'm asking for one short fix pass.

I reviewed the fix commit and the kitchen changes since round 1, at 97d4e4df0. The implementer's restatement still matches the task, so there is no misread to record.

**What is fixed:**
- **Tests (M1, M2):** the guard for an already open page now has an automated test. The lock endpoint is tested over HTTP for 401, 403, 400, 409 and 200. An agent acting for a person is refused on itself and on that person. When it locks another account, both ids are recorded.
- **History record (M3):** it now stores who acted as separate fields instead of a sentence, and the page links to those accounts. The unreleased migration was regenerated, and its table, target model and snapshot agree.
- **Smaller items (M4 to M6):** times are in UTC, the list is unnumbered and has a heading, the refusal says "locked", the glossary has an entry, and the command is marked safe to retry.

**What to fix:**
- **M7 (nit):** the new "Lock history" heading has no style. In the screenshot it is much larger than its card title "Account access" and touches the Confirm and Cancel buttons.
- **M8 (nit):** the "Account access" card is empty when there is no lock button and no history. That happens for a merged account, or for an administrator with read-only access. I missed this in round 1.

Moving the history into its own card fixes M7. Showing each card only when it has content fixes M8.

**Checks:** I ran no build, tests, audit or hooks. The record shows a clean build, passing affected tests and a passing audit after the fixes. Template smoke was not run again after them, so the pull request's CI has to confirm the default variant. The branch is two commits behind master. Both are kanban commits, and a trial merge had no conflicts.

## Reviewer detail

fix pass needed for open findings M7, M8
