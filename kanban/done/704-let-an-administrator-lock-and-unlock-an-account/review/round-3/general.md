# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 97d4e4df005d72db4a8e52317578007165113238..d8ea7ecbd415f753f1f867a0e70c1dcee2b8ddeb
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/account-lock-circuit-handler-tests.cs:17

Opportunity. The guard that ends an already open Interactive Server page had no automated test. Fixed in round 2: a test covers host registration, an anonymous circuit, and the active, locked and unlocked states, including the forced navigation to /Login. This round's delta does not touch it.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs:45

Opportunity. The lock endpoint had no HTTP test and its delegated-caller branches were untested. Fixed in round 2: HTTP tests cover 401, 403, 400, 409 and 200 with the actor in history, and delegated-rights-guard-tests.cs covers an agent acting for a person. This round's delta does not touch them.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/admin/principals/account-lock-entry-domain.cs:7

Opportunity. The history stored who acted as a formatted English string. Fixed in round 2: the entry, the contract and the regenerated migration use typed actor, subject and sync name fields, and the page links to the accounts. The links are unchanged in the new Lock history card.

### M4 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:376

Violation of the rendered-dates rule, plus list presentation. Fixed in round 2: times use UtcDateTime with the Z form and the list is an unnumbered ul. The title now comes from the Lock history card.

### M5 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/identity/identity-problems-application.cs:96

Violation. Two words were used for one state and the choice was not recorded in the product. Fixed in round 2: the refusal says 'This account is locked. Contact an administrator.', a Design region states the IsQuarantined mapping, and glossary.md has a 'locked account' row.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/admin/principals/set-account-lock/set-account-lock-contracts.cs:27

Opportunity. The desired-state command was not marked safe to retry. Fixed in round 2: Command implements IIdempotentCommand and the Design region gives the reason.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:376

Violation. The unstyled h3 'Lock history' was larger than its card title and touched the confirmation buttons. Fixed: the list is in its own Section titled 'Lock history', rendered only when LockHistory has entries. The new screenshot shows the same title style as the other cards and clear separation from the confirmation.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:354

Violation. The 'Account access' card could render with a title and no content. Fixed: it renders only when SurvivingAccount is null, and it passes Policy AdminPrincipalsManage to Section, which wraps the whole card in an AuthorizeView. Confirmed by reading the page and Section.razor; these two states were not checked in a browser.

## Reviewer notes

I reviewed the delta since round 2 (97d4e4df0..d8ea7ecbd). Its only product change is PrincipalDetailPage.razor. I read the whole page, the shared Section component it now relies on, the SetAccountLock client action, and the updated work.md and evidence record.

Both fixes are correct. Section's Policy parameter wraps the full card in an AuthorizeView, so a viewer without the manage permission sees no card, and a merged account never renders it. The lock and unlock confirmation logic is the same as before, and the loading spinner still follows the lock action. Lock history sits outside the policy, so a read-only administrator can still read it, as before.

Page check from principal-detail-page.png: the title and breadcrumb fit the content. Status shows Locked yes and Active no, which agrees with the unlock confirmation below it. Account access, Lock history and Profile are separate cards with matching titles. The history is newest first with linked accounts and UTC times.

One cosmetic effect is not raised as a finding: Section keeps its outer div when the policy hides the card, so a read-only viewer gets one extra 16px gap in the stack. That comes from the shared component, not from this page.

The record covers the change: a clean build, principal-detail-dirty-tests.cs and save-outcome-tests.cs passing, a browser check of the empty and populated history, and an audit with no failures. It says plainly that the merged and read-only cases were checked in markup only. I ran no build, test or audit command. A trial merge with the local origin/master had no conflicts.
