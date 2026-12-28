# Review round 5 — merged

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 3e65b7eb04cbb285b9a64e70c40a94869972b9dc..2f1195703836a0c60ffa1b5df8e7c67f0bf13268
- Round: 5
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 6 | 0 |
| suggestion | 0 | 5 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinked Microsoft 365 was offered for locking, already ticked. Fixed in round 2: the lock reason comes only from absence or the inclusion rule, and a revoked or removed credential on an included person gives a Skipped row. No product file changed since round 4.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:59

Violation. IDirectoryProfiles.FindAsync lost a person's directory data after an account merge. Fixed in round 2: stored account ids are resolved to their survivor through ResolveSuccessorsAsync. No product file changed since round 4.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-sync.cs:77

Violation. DirectoryProfile.Included stayed true for people who had left unless the sync itself locked them. Fixed in round 2: Apply records Included=false for every missing or excluded synced person, separately from the lock. No product file changed since round 4.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:315

Violation. The Directory sync menu entry did not follow the Microsoft 365 setting until a reload. Fixed in round 2: a successful save dispatches FetchOfferedSignInMethods. The browser check on the merged page, recorded in work.md for M11, confirms it.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Coverage was missing for PostgreSQL and the endpoint. Fixed in round 2 with a migrated PostgreSQL test and an endpoint test. No test file changed since round 4.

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

Violation. On a first match, the preview announced a name or email change that Apply does not make. Fixed in round 3: DirectoryAccounts.ProfileValues holds the replace-or-keep rule for both the preview and Apply, with a regression test. No product file changed since round 4.

### M11 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/676-research-optional-entra-profile-sync-for-generated-apps/evidence/readme.md:14

Opportunity. The Authentication page evidence showed the page from before task 714. Fixed in round 5: d06ac0e38 replaces admin-authentication.png with a capture of the reorganized page, showing the title, Organizations, Passkeys and the Directory sync menu entry. The readme line describes it correctly, and work.md records the off and on save check on the merged code without a reload.

### M12 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:77

Violation. The default generated app does not build. Trigger (produced): the template-smoke job on PR 922 fails for SmokeDefault in runs 52312994012 (4edebbe64) and 52314908458 (fe2552a1c) with `directory-store.cs(70,5): error IDE2003: Blank line required between block and subsequent statement`. No product file changed after fe2552a1c, so HEAD has the same fault. Generation removes the `#if postgres` and `#endif` lines, so the closing brace of the local function Run (source line 76) sits directly above `if (PostgresDbContext is not null)` (source line 78). In this repository the directive line hides the problem, so `dev build` passes. Impact: every app generated with the default options fails to build, and the PR gate stays red. Record gap: work.md records template-smoke only for SmokeNoPostgres in the initial implementation, never for the default variant, although AGENTS.md names the default smoke as the gate when template output changes. Fix: in RunAsync, put a blank line before `#if postgres` (after line 76), put a blank line inside the region after the if block's closing brace (after line 82), and remove the blank line after `#endif` (line 84). Both variants then have exactly one blank line between statements. Then run `./bin/dev template-smoke` for the default variant and `./bin/dev template-smoke --variant SmokeNoPostgres`, and record both under Results. The failed build stopped at this error, so fix anything the default smoke reports after it. Recurrence: the template-smoke CI job already catches this; run the default variant before the PR.

## Evidence

- nav-menu.png
- admin-authentication.png

## Reviewer summary

Round 5 review of task 676 at commit 2f1195703. The screenshot problem from round 4 (M11) is fixed, but a freshly generated default app does not build, so I am asking for a fix pass (M12).

What changed since round 4: only task notes and evidence. The new Authentication screenshot shows the reorganized page with its title, Organizations, Passkeys and the Directory sync menu entry. The notes record that the entry disappeared and came back after saving, without a reload.

What is open: the template-smoke job on PR 922 fails on both commits it ran on, 4edebbe64 and fe2552a1c. No product files changed after fe2552a1c, so the current commit has the same fault. When the template engine removes the "#if postgres" lines from directory-store.cs, a closing brace sits directly above the next "if" with no blank line. That breaks style rule IDE2003, which is a build error. This repository's own build does not show it. The other recent CI runs that have finished, including those on master, are green, so the fault comes from this task. The recorded results cover only the variant without PostgreSQL, not the default one that the PR check uses. Earlier review rounds, including mine, missed this.

The fix is to move blank lines in one file, then run template-smoke for the default variant and for SmokeNoPostgres, and record both. The failed build stopped at this error, so a further error could still appear after the fix.

I ran no build, tests or audit, as the review rules require; I read the CI job log and its error annotations. The CI run for fe2552a1c still had jobs running or queued when I looked, and I saw no CI run for the newer commits. The live check against a real organization is still Steven's to do after consent. The restated goal matches the task, so there is no misread to record. My only edit was the review disposition in work.md, left unstaged.

## Reviewer detail

fix pass needed for open findings M12
