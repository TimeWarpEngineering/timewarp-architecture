# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: e3ab13a1a9616329df42c43f3bd2619a2585408e..3e65b7eb04cbb285b9a64e70c40a94869972b9dc
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 6 | 0 |
| suggestion | 1 | 4 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinked Microsoft 365 was offered for locking, already ticked. Fixed in round 2: the lock reason comes only from absence or the inclusion rule, and a revoked or removed credential on an included person gives a Skipped row. The round 4 merge does not touch this.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:59

Violation. IDirectoryProfiles.FindAsync lost a person's directory data after an account merge. Fixed in round 2: stored account ids are resolved to their survivor through ResolveSuccessorsAsync. The round 4 merge does not touch this.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-sync.cs:77

Violation. DirectoryProfile.Included stayed true for people who had left unless the sync itself locked them. Fixed in round 2: Apply records Included=false for every missing or excluded synced person, separately from the lock. The round 4 merge does not touch this.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:315

Violation. The Directory sync menu entry did not follow the Microsoft 365 setting until a reload. Fixed in round 2: a successful save dispatches FetchOfferedSignInMethods. Rechecked in round 4: the call survived the merge with the reorganized page, and Move_The_Form_To_The_Saved_Response still checks both the state and the menu link.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Coverage was missing for PostgreSQL and the endpoint. Fixed in round 2 with a migrated PostgreSQL test and an endpoint test. The round 4 merge does not change this file.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:73

Opportunity. Failures were discarded without a trace. Fixed in round 2: the exception type, HTTP status and SQLSTATE are logged without the message, and only DirectoryBusyException gives 409.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:115

Opportunity. The preview did not say what would change. Fixed in round 2: Changed rows show old and new values and label a first match.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/directory-profiles-application.cs:10

Opportunity. The product seam sat where application handlers could not use it. Fixed in round 2: IDirectoryProfiles, IDirectoryInclusion and their records are in an identity -application.cs file, and the guide says so.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-reader.cs:63

Opportunity. One user with a null userType blocked the sync for the whole organization. Fixed in round 2: null counts as unclassified, and a missing property still fails the read.

### M10 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:125

Violation. On a first match, the preview announced a name or email change that Apply does not make. Fixed in round 3: DirectoryAccounts.ProfileValues holds the replace-or-keep rule for both the preview and Apply, with a regression test. The round 4 merge does not touch this.

### M11 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/676-research-optional-entra-profile-sync-for-generated-apps/evidence/readme.md:14

Opportunity. The recorded evidence for the Authentication page shows a page this branch no longer has. Trigger (produced): merge fe2552a1c brought in task 714's reorganized AuthenticationPage.razor, but evidence/admin-authentication.png was last recorded in 171f82bb5, before that merge. It shows 'Accepted tenant list', 'Add tenant id' and a long tenant-id help paragraph, which are gone from source; the current page has 'Organizations', one 'Domain or organization ID' box and a 'Passkeys' section. Impact: evidence/readme.md says the image covers AuthenticationPage, and How to validate links it as the result of the save check, so the evidence misdescribes the page being merged. Nobody has recorded the reorganized page with the Directory sync entry; the post-merge 'smoke' in work.md is only the draft test. Fix: on the merged code, repeat the browser check (save Microsoft 365 sign-in off, then on, without reloading), replace admin-authentication.png with a capture that includes the page title and the Directory sync menu entry, and record the check under CI conflict resolution in work.md. No product code change is expected. Recurrence: an evidence check that flags an image older than the last change to a component it says it covers.

## Evidence

- nav-menu.png
- admin-authentication.png

## Reviewer summary

Round 4 review of task 676 at commit 3e65b7eb0. The merge of master into the branch is sound, but one screenshot is out of date, so I am asking for a small fix pass (M11). The ten earlier findings stay fixed.

What changed since round 3: the branch merged master, which brought in the reorganized Authentication page from task 714. The only conflict was in the Authentication page tests. It was resolved correctly: the task's test setup moved into master's new shared test host, the duplicate scripted server was removed, all 18 of master's tests are still there, and the two directory sync checks were kept. The product change on that page, which refreshes the menu after a save, survived the merge.

What is open: evidence/admin-authentication.png was taken before the merge. It shows labels such as "Accepted tenant list" and "Add tenant id" that no longer exist on the page. No screenshot shows the reorganized page together with the Directory sync menu entry. The fix is to repeat the save check in a browser on the merged code and replace that image. No product code change is expected.

I ran no build, tests or audit, as the review rules require. The implementer's record after the merge shows a clean build, 18 of 18 Authentication page tests passing, and an audit with 0 failures and 4 warnings.

Still to know before merging: CI on PR 922 had not finished when I looked (one job was queued). The template smoke test without PostgreSQL is recorded only for the first implementation. The live check against a real organization is still Steven's to do after consent.

The restated goal matches the task, so there is no misread to record. My only edit was the review disposition in work.md, left unstaged.

## Reviewer detail

fix pass needed for open findings M11
